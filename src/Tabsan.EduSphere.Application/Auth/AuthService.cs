using Tabsan.EduSphere.Application.DTOs.Auth;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Domain.Activity;
using Tabsan.EduSphere.Domain.Auditing;
using Tabsan.EduSphere.Domain.Identity;
using Tabsan.EduSphere.Domain.Interfaces;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Tabsan.EduSphere.Application.Auth;

/// <summary>
/// Orchestrates the login / logout / token-refresh / change-password workflows.
/// Depends only on Application-layer interfaces — no direct Infrastructure or EF Core references.
/// </summary>
public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepo;
    private readonly IUserSessionRepository _sessionRepo;
    private readonly ITokenService _tokenService;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAuditService _audit;
    private readonly IPasswordHistoryRepository _passwordHistory;
    private readonly ILicenseRepository _licenseRepo;
    private readonly ITotpService _totp;
    private readonly ITwoFactorStateStore _twoFactorState;
    private readonly AuthSecurityOptions _security;
    // Phase 3 - Login Activity Monitoring
    private readonly ILoginActivityRepository _loginActivity;
    // Plan M1.4 - optional so existing constructions (tests, tools) keep working without SSO.
    private readonly ISsoLoginPolicy? _ssoPolicy;
    // Demo installations only: the shared demo sign-in (off unless DemoLogin:Enabled).
    private readonly DemoLoginOptions _demo;

    public AuthService(
        IUserRepository userRepo,
        IUserSessionRepository sessionRepo,
        ITokenService tokenService,
        IPasswordHasher passwordHasher,
        IAuditService audit,
        IPasswordHistoryRepository passwordHistory,
        ILicenseRepository licenseRepo,
        ITotpService totp,
        ITwoFactorStateStore twoFactorState,
        IOptions<AuthSecurityOptions> security,
        ILoginActivityRepository? loginActivity = null,
        ISsoLoginPolicy? ssoPolicy = null,
        IOptions<DemoLoginOptions>? demoLogin = null)
    {
        _userRepo        = userRepo;
        _sessionRepo     = sessionRepo;
        _tokenService    = tokenService;
        _passwordHasher  = passwordHasher;
        _audit           = audit;
        _passwordHistory = passwordHistory;
        _licenseRepo     = licenseRepo;
        _totp            = totp;
        _twoFactorState  = twoFactorState;
        _security        = security.Value;
        _loginActivity   = loginActivity!;
        _ssoPolicy       = ssoPolicy;
        _demo            = demoLogin?.Value ?? new DemoLoginOptions();
    }

    public Task<AuthSecurityProfileResponse> GetSecurityProfileAsync(CancellationToken ct = default)
        => Task.FromResult(new AuthSecurityProfileResponse(
            MfaEnabled: _security.Mfa.Enabled,
            RequireMfaForPasswordLogin: _security.Mfa.RequireForPasswordLogin,
            RequireMfaForPrivilegedRolesOnly: _security.Mfa.RequireForPrivilegedRolesOnly,
            PrivilegedMfaRoles: _security.Mfa.PrivilegedRoles,
            SsoEnabled: _security.Sso.Enabled,
            SsoProvider: string.IsNullOrWhiteSpace(_security.Sso.Provider) ? null : _security.Sso.Provider,
            SsoLoginUrl: string.IsNullOrWhiteSpace(_security.Sso.LoginUrl) ? null : _security.Sso.LoginUrl,
            SessionRiskEnabled: _security.SessionRisk.Enabled,
            BlockHighRiskLogin: _security.SessionRisk.BlockHighRiskLogin));

    // ── Login ──────────────────────────────────────────────────────────────────

    /// <summary>
    /// Looks up the user by username, verifies the password, and on success:
    /// 1. Checks the license concurrent-user limit (P2-S1-01 / P2-S2-01).
    /// 2. Records the login timestamp on the user aggregate.
    /// 3. Creates a new UserSession row with the hashed refresh token.
    /// 4. Returns a LoginResult.Ok containing the signed JWT and the raw refresh token.
    /// Returns LoginResult.Fail when credentials are wrong, the account is inactive,
    /// or the concurrent session limit has been reached.
    /// SuperAdmin is always exempt from the concurrency check (P2-S1-02).
    /// </summary>
    public async Task<LoginResult> LoginAsync(LoginRequest request, string? ipAddress, CancellationToken ct = default)
    {
        var user = await _userRepo.GetByUsernameAsync(request.Username, ct);
        if (user is null || !user.IsActive)
        {
            await _audit.LogAsync(new AuditLog(
                "LoginFailed",
                "User",
                entityId: null,
                oldValuesJson: null,
                newValuesJson: "{\"reason\":\"inactive_or_not_found\",\"username\":\"" + request.Username + "\"}",
                ipAddress: ipAddress), ct);
            await RecordLoginActivityAsync(null, request.Username, ipAddress, null, request.DeviceInfo,
                false, nameof(LoginFailureReason.InvalidCredentials), null, false, ct, authMethod: "password");
            return LoginResult.Fail(LoginFailureReason.InvalidCredentials);
        }

        // Check lockout before password verification
        if (user.IsCurrentlyLockedOut())
        {
            await _audit.LogAsync(new AuditLog(
                "LoginFailed",
                "User",
                entityId: user.Id.ToString(),
                actorUserId: user.Id,
                newValuesJson: "{\"reason\":\"locked_out\"}",
                ipAddress: ipAddress), ct);
            await RecordLoginActivityAsync(user.Id, request.Username, ipAddress, null, request.DeviceInfo,
                false, nameof(LoginFailureReason.InvalidCredentials), null, true, ct, authMethod: "password");
            return LoginResult.Fail(LoginFailureReason.InvalidCredentials);
        }

        if (!_passwordHasher.Verify(user.PasswordHash, request.Password))
        {
            // Record failed attempt — locks the account after 5 consecutive failures for 15 minutes
            user.RecordFailedLoginAttempt(maxFailedAttempts: 5, lockoutDurationMinutes: 15);
            _userRepo.Update(user);
            await _userRepo.SaveChangesAsync(ct);

            await _audit.LogAsync(new AuditLog(
                "LoginFailed",
                "User",
                entityId: user.Id.ToString(),
                actorUserId: user.Id,
                newValuesJson: "{\"reason\":\"invalid_password\",\"failedAttempts\":" + user.FailedLoginAttempts + "}",
                ipAddress: ipAddress), ct);

            await RecordLoginActivityAsync(user.Id, request.Username, ipAddress, null, request.DeviceInfo,
                false, nameof(LoginFailureReason.InvalidCredentials), null, user.IsCurrentlyLockedOut(), ct, authMethod: "password");
            return LoginResult.Fail(LoginFailureReason.InvalidCredentials);
        }

        // Plan M1.4: checked only after the password is verified, so the policy is not revealed to guessers.
        if (_ssoPolicy is not null && await _ssoPolicy.IsPasswordLoginBlockedAsync(user, ct))
        {
            await _audit.LogAsync(new AuditLog(
                "LoginBlockedSsoOnly",
                "User",
                entityId: user.Id.ToString(),
                actorUserId: user.Id,
                ipAddress: ipAddress), ct);
            await RecordLoginActivityAsync(user.Id, request.Username, ipAddress, null, request.DeviceInfo,
                false, nameof(LoginFailureReason.SsoRequired), null, false, ct, authMethod: "password");
            return LoginResult.Fail(LoginFailureReason.SsoRequired);
        }

        // Demo installations: the demo password is verified above; the session opens the chosen role's account.
        if (_demo.IsDemoUsername(user.Username))
            return await CompleteDemoLoginAsync(user, request, ipAddress, ct);

        return await CompleteLoginAsync(user, request.Username, request.MfaCode, mfaSatisfiedExternally: false,
            ipAddress, request.DeviceInfo, loginMethod: null, ct);
    }

    /// <summary>
    /// The shared demo sign-in (<see cref="DemoLoginOptions"/>): after the demo account's own password was verified, opens the
    /// account configured for <see cref="LoginRequest.DemoRole"/> (the first role when none is given). The session, tokens and
    /// every page then belong to that account. Its MFA and password ageing are not applied (method "demo"); both accounts are
    /// audited. Fails like wrong credentials when the role is unknown or its account is missing, inactive or locked.
    /// </summary>
    private async Task<LoginResult> CompleteDemoLoginAsync(User demoUser, LoginRequest request, string? ipAddress, CancellationToken ct)
    {
        var choice = _demo.Resolve(request.DemoRole);
        var target = choice is null ? null : await _userRepo.GetByUsernameAsync(choice.Username, ct);
        if (choice is null || target is null || !target.IsActive || target.IsCurrentlyLockedOut())
        {
            await _audit.LogAsync(new AuditLog(
                "LoginFailed",
                "User",
                entityId: demoUser.Id.ToString(),
                actorUserId: demoUser.Id,
                newValuesJson: JsonSerializer.Serialize(new { reason = "demo_role_unavailable", role = request.DemoRole, account = choice?.Username }),
                ipAddress: ipAddress), ct);
            await RecordLoginActivityAsync(demoUser.Id, request.Username, ipAddress, null, request.DeviceInfo,
                false, nameof(LoginFailureReason.InvalidCredentials), null, false, ct, authMethod: "demo");
            return LoginResult.Fail(LoginFailureReason.InvalidCredentials);
        }

        demoUser.RecordLogin(); // the demo password was right: clear its failed attempts
        _userRepo.Update(demoUser);
        await _audit.LogAsync(new AuditLog(
            "DemoLogin",
            "User",
            entityId: target.Id.ToString(),
            actorUserId: demoUser.Id,
            newValuesJson: JsonSerializer.Serialize(new { role = choice.Role, account = target.Username }),
            ipAddress: ipAddress), ct);

        return await CompleteLoginAsync(target, target.Username, mfaCode: null, mfaSatisfiedExternally: true,
            ipAddress, request.DeviceInfo, loginMethod: "demo", ct);
    }

    // ── Plan M1: SSO login ─────────────────────────────────────────────────────

    /// <summary>
    /// Plan M1 Stage M1.2 — completes a sign-in for a user already authenticated by an external
    /// identity provider (the caller has validated the id_token and resolved the linked user).
    /// Applies the same gates as password login (active, lockout, MFA, session risk, license
    /// concurrency) and issues the standard EduSphere JWT + refresh token.
    /// Password ageing / forced password change are not applied to SSO sign-ins.
    /// </summary>
    public async Task<LoginResult> ExternalLoginAsync(
        Guid userId, string provider, string? mfaCode, bool mfaSatisfiedExternally,
        string? ipAddress, string? deviceInfo, CancellationToken ct = default)
    {
        var user = await _userRepo.GetByIdAsync(userId, ct);
        if (user is null || !user.IsActive || user.IsCurrentlyLockedOut())
        {
            await _audit.LogAsync(new AuditLog(
                "LoginFailed",
                "User",
                entityId: userId.ToString(),
                newValuesJson: "{\"reason\":\"sso_user_inactive_or_locked\",\"provider\":\"" + provider + "\"}",
                ipAddress: ipAddress), ct);
            await RecordLoginActivityAsync(user?.Id, user?.Username ?? "sso:" + provider, ipAddress, null, deviceInfo,
                false, nameof(LoginFailureReason.InvalidCredentials), null, user?.IsCurrentlyLockedOut() ?? false, ct, authMethod: "sso:" + provider);
            return LoginResult.Fail(LoginFailureReason.InvalidCredentials);
        }

        return await CompleteLoginAsync(user, user.Username, mfaCode, mfaSatisfiedExternally,
            ipAddress, deviceInfo, loginMethod: provider == "Card" ? "card" : "sso:" + provider, ct);
    }

    /// <summary>
    /// Shared tail of every primary authentication (password or SSO): MFA, session risk,
    /// license concurrency, session creation and token issuance.
    /// <paramref name="loginMethod"/> is null for password login, otherwise e.g. "sso:Microsoft".
    /// </summary>
    private async Task<LoginResult> CompleteLoginAsync(
        User user, string loginName, string? mfaCode, bool mfaSatisfiedExternally,
        string? ipAddress, string? deviceInfo, string? loginMethod, CancellationToken ct)
    {
        var roleName = user.Role?.Name ?? string.Empty;

        // MFA is enforced only when the user has individually enabled it
        // (MfaIsEnabled = true + valid TOTP secret stored).
        // Deployment policy (RequireForPasswordLogin/RequireForPrivilegedRolesOnly)
        // informs the UI but does not block login — only individual MFA setup gates access.
        var userHasMfa = user.MfaIsEnabled && !string.IsNullOrWhiteSpace(user.MfaTotpSecret);

        // Plan M1: an IdP-asserted MFA (when trusted by tenant policy) satisfies the TOTP step.
        if (userHasMfa && !mfaSatisfiedExternally)
        {
            var provided = mfaCode?.Trim();
            if (string.IsNullOrWhiteSpace(provided))
            {
                await _audit.LogAsync(new AuditLog(
                    "MfaCodeMissing",
                    "User",
                    entityId: user.Id.ToString(),
                    actorUserId: user.Id,
                    ipAddress: ipAddress), ct);
                await RecordLoginActivityAsync(user.Id, loginName, ipAddress, null, deviceInfo,
                    false, nameof(LoginFailureReason.MfaCodeRequired), null, false, ct, authMethod: loginMethod ?? "password");
                return LoginResult.Fail(LoginFailureReason.MfaCodeRequired);
            }

            // Get decrypted secret via the TwoFactor state store (secrets are Data Protection encrypted).
            var snapshot = await _twoFactorState.GetAsync(user.Id, ct);
            var decryptedSecret = snapshot?.SecretKey;

            var validTotp = !string.IsNullOrWhiteSpace(decryptedSecret)
                && _totp.ValidateCode(
                    decryptedSecret,
                    provided,
                    DateTime.UtcNow,
                    _security.Mfa.TotpDigits,
                    _security.Mfa.TotpStepSeconds,
                    _security.Mfa.TotpAllowedDriftWindows);

            if (!validTotp)
            {
                var recoveryHash = HashRecoveryCode(provided);
                var usedRecovery = user.TryConsumeRecoveryCodeHash(recoveryHash);
                if (usedRecovery)
                {
                    _userRepo.Update(user);
                    await _userRepo.SaveChangesAsync(ct);

                    await _audit.LogAsync(new AuditLog(
                        "MfaRecoveryCodeUsed",
                        "User",
                        entityId: user.Id.ToString(),
                        actorUserId: user.Id,
                        ipAddress: ipAddress), ct);
                }
                else
                {
                    await _audit.LogAsync(new AuditLog(
                        "MfaCodeInvalid",
                        "User",
                        entityId: user.Id.ToString(),
                        actorUserId: user.Id,
                        ipAddress: ipAddress), ct);
                    await RecordLoginActivityAsync(user.Id, loginName, ipAddress, null, deviceInfo,
                        false, nameof(LoginFailureReason.InvalidMfaCode), null, false, ct, authMethod: loginMethod ?? "password");
                    return LoginResult.Fail(LoginFailureReason.InvalidMfaCode);
                }
            }
        }

        var riskLevel = "low";
        if (_security.SessionRisk.Enabled)
        {
            var mostRecentSession = await _sessionRepo.GetMostRecentByUserIdAsync(user.Id, ct);
            riskLevel = CalculateRiskLevel(ipAddress, mostRecentSession?.IpAddress);

            if (string.Equals(riskLevel, "high", StringComparison.OrdinalIgnoreCase)
                && _security.SessionRisk.BlockHighRiskLogin)
            {
                await _audit.LogAsync(new AuditLog(
                    "LoginBlockedByRisk",
                    "User",
                    entityId: user.Id.ToString(),
                    actorUserId: user.Id,
                    oldValuesJson: "{\"previousIp\":\"" + (mostRecentSession?.IpAddress ?? string.Empty) + "\"}",
                    newValuesJson: "{\"currentIp\":\"" + (ipAddress ?? string.Empty) + "\",\"riskLevel\":\"" + riskLevel + "\"}",
                    ipAddress: ipAddress), ct);
                await RecordLoginActivityAsync(user.Id, loginName, ipAddress, null, deviceInfo,
                    false, nameof(LoginFailureReason.SessionRiskBlocked), riskLevel, false, ct, authMethod: loginMethod ?? "password");
                return LoginResult.Fail(LoginFailureReason.SessionRiskBlocked);
            }

            if (string.Equals(riskLevel, "medium", StringComparison.OrdinalIgnoreCase) && _security.SessionRisk.AuditMediumRiskLogin)
            {
                await _audit.LogAsync(new AuditLog(
                    "LoginRiskObserved",
                    "User",
                    entityId: user.Id.ToString(),
                    actorUserId: user.Id,
                    newValuesJson: "{\"riskLevel\":\"medium\"}",
                    ipAddress: ipAddress), ct);
            }
        }

        // ── P2-S1-01 / P2-S2-01: Concurrent user limit enforcement ────────────
        // SuperAdmin (P2-S1-02) is always exempt so the portal is never locked out.
        var isSuperAdmin = string.Equals(user.Role?.Name, "SuperAdmin",
                                         StringComparison.OrdinalIgnoreCase);

        if (!isSuperAdmin)
        {
            var license = await _licenseRepo.GetCurrentAsync(ct);
            // MaxUsers == 0 means the license is in "All Users" / unlimited mode (P2-S2-01).
            if (license is not null && license.MaxUsers > 0)
            {
                var activeSessions = await _sessionRepo.CountActiveSessionsAsync(ct);
                if (activeSessions >= license.MaxUsers)
                {
                    await RecordLoginActivityAsync(user.Id, loginName, ipAddress, null, deviceInfo,
                        false, nameof(LoginFailureReason.ConcurrencyLimitReached), riskLevel, false, ct, authMethod: loginMethod ?? "password");
                    return LoginResult.Fail(LoginFailureReason.ConcurrencyLimitReached);
                }
            }
        }

        var rawRefresh = _tokenService.GenerateRefreshToken();
        var refreshHash = _tokenService.HashRefreshToken(rawRefresh);
        var refreshExpiry = _tokenService.GetRefreshTokenExpiry();

        var session = new UserSession(user.Id, refreshHash, refreshExpiry, deviceInfo: deviceInfo, ipAddress: ipAddress);
        // Phase 2: Mark initial activity on session creation
        session.TouchActivity();
        await _sessionRepo.AddAsync(session, ct);

        user.RecordLogin();
        _userRepo.Update(user);
        await _userRepo.SaveChangesAsync(ct);
        await _sessionRepo.SaveChangesAsync(ct);

        // Phase 2: Check password ageing
        // Password ageing does not apply to SSO sign-ins (the IdP owns the credential).
        var passwordExpired = loginMethod is null
            && _security.PasswordAgeing.MaxPasswordAgeDays > 0
            && user.IsPasswordExpired(_security.PasswordAgeing.MaxPasswordAgeDays);

        await _audit.LogAsync(new AuditLog("Login", "User", user.Id.ToString(),
            actorUserId: user.Id,
            newValuesJson: "{\"riskLevel\":\"" + riskLevel + "\",\"mfaEnabled\":" + userHasMfa.ToString().ToLowerInvariant()
                + (loginMethod is null ? string.Empty : ",\"method\":\"" + loginMethod + "\"") + "}",
            ipAddress: ipAddress), ct);

        await RecordLoginActivityAsync(user.Id, loginName, ipAddress, null, deviceInfo,
            true, null, riskLevel, false, ct, authMethod: loginMethod ?? "password");

        return LoginResult.Ok(new LoginResponse(
            AccessToken: _tokenService.GenerateAccessToken(user),
            RefreshToken: rawRefresh,
            AccessTokenExpiry: DateTime.UtcNow.AddMinutes(15),
            Role: user.Role?.Name ?? string.Empty,
            UserId: user.Id,
            Username: user.Username,
            MustChangePassword: (loginMethod is null && user.MustChangePassword) || passwordExpired,
            MfaEnabled: userHasMfa,
            SsoEnabled: _security.Sso.Enabled,
            SsoProvider: string.IsNullOrWhiteSpace(_security.Sso.Provider) ? null : _security.Sso.Provider,
            SessionRiskLevel: riskLevel,
            PasswordExpired: passwordExpired,
            PasswordMaxAgeDays: _security.PasswordAgeing.MaxPasswordAgeDays > 0 ? _security.PasswordAgeing.MaxPasswordAgeDays : null));
    }

    // ── Refresh ────────────────────────────────────────────────────────────────

    /// <summary>
    /// Finds the active session matching the presented refresh token hash.
    /// On success: revokes the old session, creates a new one (rotation),
    /// and returns a new access + refresh token pair.
    /// Returns null when no valid session is found.
    /// </summary>
    public async Task<LoginResponse?> RefreshAsync(string rawRefreshToken, string? ipAddress, CancellationToken ct = default)
    {
        var hash = _tokenService.HashRefreshToken(rawRefreshToken);

        var session = await _sessionRepo.GetActiveByHashAsync(hash, ct);

        if (session is null || !session.IsActive)
            return null;

        // Phase 2: Check idle session timeout before allowing refresh
        if (_security.SessionTimeout.Enabled
            && !session.IsActiveWithinIdleTimeout(_security.SessionTimeout.IdleTimeoutMinutes))
            return null;

        var user = await _userRepo.GetByIdAsync(session.UserId, ct);
        if (user is null || !user.IsActive)
            return null;

        // Rotate: revoke old session and issue a fresh one.
        var newRawRefresh = _tokenService.GenerateRefreshToken();
        var newHash = _tokenService.HashRefreshToken(newRawRefresh);
        var newExpiry = _tokenService.GetRefreshTokenExpiry();

        session.Rotate(newHash, newExpiry);
        // Phase 2: Mark activity on token refresh
        session.TouchActivity();
        _sessionRepo.Update(session);
        await _sessionRepo.SaveChangesAsync(ct);

        return new LoginResponse(
            AccessToken: _tokenService.GenerateAccessToken(user),
            RefreshToken: newRawRefresh,
            AccessTokenExpiry: DateTime.UtcNow.AddMinutes(15),
            Role: user.Role?.Name ?? string.Empty,
            UserId: user.Id,
            Username: user.Username,
            MfaEnabled: _security.Mfa.Enabled && _security.Mfa.RequireForPasswordLogin,
            SsoEnabled: _security.Sso.Enabled,
            SsoProvider: string.IsNullOrWhiteSpace(_security.Sso.Provider) ? null : _security.Sso.Provider,
            SessionRiskLevel: "low");
    }

    // ── Logout ─────────────────────────────────────────────────────────────────

    /// <summary>
    /// Revokes the session associated with the presented refresh token hash.
    /// Subsequent refresh calls with the same token will return null (invalid).
    /// </summary>
    public async Task LogoutAsync(string rawRefreshToken, CancellationToken ct = default)
    {
        var hash = _tokenService.HashRefreshToken(rawRefreshToken);

        var session = await _sessionRepo.GetActiveByHashAsync(hash, ct);
        if (session is null) return;

        session.Revoke();
        _sessionRepo.Update(session);
        await _sessionRepo.SaveChangesAsync(ct);

        await _audit.LogAsync(new AuditLog("Logout", "UserSession", session.Id.ToString(),
            actorUserId: session.UserId), ct);
    }

    // ── Change Password ────────────────────────────────────────────────────────

    /// <summary>
    /// Verifies the current password matches the stored hash, then replaces it.
    /// Returns false when the old password is wrong — does not update anything.
    /// </summary>
    public async Task<bool> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken ct = default)
    {
        var user = await _userRepo.GetByIdAsync(userId, ct);
        if (user is null) return false;

        if (!_passwordHasher.Verify(user.PasswordHash, request.CurrentPassword))
            return false;

        // Enforce no-reuse of last 5 passwords (includes current hash).
        var recentHashes = await _passwordHistory.GetRecentAsync(userId, 5, ct);
        if (recentHashes.Any(h => _passwordHasher.Verify(h.PasswordHash, request.NewPassword)))
            return false; // new password matches a recent one

        var newHash = _passwordHasher.Hash(request.NewPassword);
        user.UpdatePasswordHash(newHash);
        _userRepo.Update(user);
        await _userRepo.SaveChangesAsync(ct);

        // Record in password history with Phase 2 archival expiry.
        var historyExpiry = _security.PasswordAgeing.MaxPasswordAgeDays > 0
            ? DateTime.UtcNow.AddDays(_security.PasswordAgeing.MaxPasswordAgeDays * 2)
            : (DateTime?)null;
        await _passwordHistory.AddAsync(new PasswordHistoryEntry(userId, newHash, historyExpiry), ct);
        await _passwordHistory.SaveChangesAsync(ct);

        await _audit.LogAsync(new AuditLog("ChangePassword", "User", userId.ToString(),
            actorUserId: userId), ct);

        return true;
    }

    public async Task<MfaSetupResponse?> BeginMfaSetupAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _userRepo.GetByIdAsync(userId, ct);
        if (user is null || !user.IsActive)
            return null;

        var secret = _totp.GenerateSecret();
        var recoveryCodes = GenerateRecoveryCodes(_security.Mfa.RecoveryCodeCount);
        var recoveryHashesJson = JsonSerializer.Serialize(recoveryCodes.Select(HashRecoveryCode).ToList());

        user.SetMfaEnrollment(secret, recoveryHashesJson);
        _userRepo.Update(user);
        await _userRepo.SaveChangesAsync(ct);

        var accountName = string.IsNullOrWhiteSpace(user.Email) ? user.Username : user.Email;
        var provisioningUri = _totp.BuildProvisioningUri(
            _security.Mfa.TotpIssuer,
            accountName,
            secret,
            _security.Mfa.TotpDigits,
            _security.Mfa.TotpStepSeconds);

        await _audit.LogAsync(new AuditLog("MfaSetupStarted", "User", user.Id.ToString(), actorUserId: user.Id), ct);

        return new MfaSetupResponse(
            Enabled: user.MfaIsEnabled,
            Secret: secret,
            ProvisioningUri: provisioningUri,
            RecoveryCodes: recoveryCodes);
    }

    public async Task<bool> EnableMfaAsync(Guid userId, EnableMfaRequest request, CancellationToken ct = default)
    {
        var user = await _userRepo.GetByIdAsync(userId, ct);
        if (user is null || !user.IsActive || string.IsNullOrWhiteSpace(user.MfaTotpSecret))
            return false;

        // Get decrypted secret via the TwoFactor state store.
        var snapshot = await _twoFactorState.GetAsync(userId, ct);
        var decryptedSecret = snapshot?.SecretKey;
        if (string.IsNullOrWhiteSpace(decryptedSecret))
            return false;

        var valid = _totp.ValidateCode(
            decryptedSecret,
            request.Code,
            DateTime.UtcNow,
            _security.Mfa.TotpDigits,
            _security.Mfa.TotpStepSeconds,
            _security.Mfa.TotpAllowedDriftWindows);

        if (!valid)
            return false;

        user.EnableMfa();
        _userRepo.Update(user);
        await _userRepo.SaveChangesAsync(ct);

        await _audit.LogAsync(new AuditLog("MfaEnabled", "User", user.Id.ToString(), actorUserId: user.Id), ct);
        return true;
    }

    public async Task<MfaRecoveryCodesResponse?> RegenerateRecoveryCodesAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _userRepo.GetByIdAsync(userId, ct);
        if (user is null || !user.IsActive || !user.MfaIsEnabled)
            return null;

        var recoveryCodes = GenerateRecoveryCodes(_security.Mfa.RecoveryCodeCount);
        var recoveryHashesJson = JsonSerializer.Serialize(recoveryCodes.Select(HashRecoveryCode).ToList());
        user.ReplaceRecoveryCodeHashes(recoveryHashesJson);

        _userRepo.Update(user);
        await _userRepo.SaveChangesAsync(ct);

        await _audit.LogAsync(new AuditLog("MfaRecoveryCodesRegenerated", "User", user.Id.ToString(), actorUserId: user.Id), ct);
        return new MfaRecoveryCodesResponse(recoveryCodes);
    }

    // ── Force Change Password (P4-S2-02) ──────────────────────────────────────

    /// <summary>
    /// Sets a new password for a user who is flagged with MustChangePassword = true.
    /// Requires the old/current password for verification before changing.
    /// Clears MustChangePassword on success.
    /// Returns false when the user is not found, old password is wrong, or the new password is invalid.
    /// </summary>
    public async Task<bool> ForceChangePasswordAsync(Guid userId, string currentPassword, string newPassword, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(currentPassword) || string.IsNullOrWhiteSpace(newPassword))
            return false;

        var user = await _userRepo.GetByIdAsync(userId, ct);
        if (user is null) return false;
        if (!user.MustChangePassword) return false;

        if (!_passwordHasher.Verify(user.PasswordHash, currentPassword))
            return false;

        var recentHashes = await _passwordHistory.GetRecentAsync(userId, 5, ct);
        if (recentHashes.Any(h => _passwordHasher.Verify(h.PasswordHash, newPassword)))
            return false;

        var newHash = _passwordHasher.Hash(newPassword);
        // Phase 2: UpdatePasswordHash now sets LastPasswordChangedAt and clears MustChangePassword
        user.UpdatePasswordHash(newHash);
        _userRepo.Update(user);
        await _userRepo.SaveChangesAsync(ct);

        // Record in password history so that re-use rules apply going forward.
        var historyExpiry = _security.PasswordAgeing.MaxPasswordAgeDays > 0
            ? DateTime.UtcNow.AddDays(_security.PasswordAgeing.MaxPasswordAgeDays * 2)
            : (DateTime?)null;
        await _passwordHistory.AddAsync(new PasswordHistoryEntry(userId, newHash, historyExpiry), ct);
        await _passwordHistory.SaveChangesAsync(ct);

        await _audit.LogAsync(new AuditLog("ForceChangePassword", "User", userId.ToString(),
            actorUserId: userId), ct);

        return true;
    }

    // ── Phase 3: Login Activity Recording ──────────────────────────────────────

    /// <summary>
    /// Writes a structured login activity record for every attempt (success or failure).
    /// Fire-and-forget — failures in activity recording do not affect the login flow.
    /// </summary>
    private async Task RecordLoginActivityAsync(
        Guid? userId, string username, string? ipAddress, string? userAgent,
        string? deviceInfo, bool isSuccess, string? failureReason,
        string? riskLevel, bool userIsLockedOut, CancellationToken ct, string? authMethod = null)
    {
        try
        {
            var entry = new LoginActivityLog(
                userId, username, DateTime.UtcNow,
                ipAddress, userAgent, deviceInfo,
                isSuccess, failureReason, riskLevel, userIsLockedOut, authMethod);
            await _loginActivity.AddAsync(entry, ct);
            await _loginActivity.SaveChangesAsync(ct);
        }
        catch
        {
            // Non-fatal — login flow must not be blocked by activity recording failures.
        }
    }

    private static string CalculateRiskLevel(string? currentIp, string? previousIp)
    {
        if (string.IsNullOrWhiteSpace(currentIp)) return "medium";
        if (string.IsNullOrWhiteSpace(previousIp)) return "low";
        return string.Equals(currentIp, previousIp, StringComparison.OrdinalIgnoreCase)
            ? "low"
            : "high";
    }

    private bool IsPrivilegedRole(string roleName)
    {
        if (string.IsNullOrWhiteSpace(roleName))
            return false;

        return _security.Mfa.PrivilegedRoles.Any(r =>
            string.Equals(r, roleName, StringComparison.OrdinalIgnoreCase));
    }

    private static List<string> GenerateRecoveryCodes(int count)
    {
        var result = new List<string>(count);
        for (var i = 0; i < count; i++)
        {
            var raw = Convert.ToHexString(RandomNumberGenerator.GetBytes(5));
            result.Add($"{raw[..5]}-{raw[5..]}".ToLowerInvariant());
        }

        return result;
    }

    private static string HashRecoveryCode(string code)
    {
        var normalized = code.Replace("-", string.Empty, StringComparison.Ordinal).Trim().ToUpperInvariant();
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
        return Convert.ToHexString(bytes);
    }
}
