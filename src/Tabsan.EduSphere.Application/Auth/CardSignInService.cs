using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Tabsan.EduSphere.Application.DTOs.Auth;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.Lms.Activities;
using Tabsan.EduSphere.Domain.Auditing;
using Tabsan.EduSphere.Domain.Identity;
using Tabsan.EduSphere.Domain.Interfaces;
using Tabsan.EduSphere.Domain.Notifications;

namespace Tabsan.EduSphere.Application.Auth;

/// <param name="OpenUntil">Students may sign in with their cards until then; null = not now.</param>
public sealed record CardCourseDto(Guid Id, string Name, int Students, int WithCard, DateTime? OpenUntil);
/// <param name="TwoFactor">The account needs an authenticator code, so a card cannot be used.</param>
public sealed record CardStudentDto(Guid StudentProfileId, string Name, string RegistrationNumber, bool HasCard, bool LessonsOnly, DateTime? ExpiresAt, DateTime? LastUsedAt, bool TwoFactor);
public sealed record CardCourseDetailDto(CardCourseDto Course, IReadOnlyList<CardStudentDto> Students, bool MayWorkAnyTime);

/// <param name="StudentProfileIds">Null or empty = everybody in the course.</param>
/// <param name="AnyTime">Admins: the cards also work outside lessons.</param>
public sealed record MakeCardsRequest(IReadOnlyList<Guid>? StudentProfileIds, int Days, bool AnyTime);
public sealed record OpenCardSignInRequest(int Minutes);
public sealed record CardSignInRequest(string? Code, string? DeviceInfo = null);

/// <summary>A code, shown once: it is printed or scanned, and only its hash is kept.</summary>
public sealed record MadeCardDto(Guid StudentProfileId, string Name, string RegistrationNumber, string Code, DateTime ExpiresAt, bool LessonsOnly);
public sealed record MadeCardsDto(string Course, IReadOnlyList<MadeCardDto> Cards, int Skipped);

public sealed record CardOffering(Guid Id, string Name, Guid? TeacherUserId, Guid DepartmentId, Guid? TenantId);
public sealed record CardPerson(Guid OfferingId, Guid StudentProfileId, Guid UserId, string Name, string RegistrationNumber, bool TwoFactor);

public interface ICardSignInStore
{
    /// <summary>The courses a teacher teaches, or those of these departments (null = every course); running ones only.</summary>
    Task<IReadOnlyList<CardOffering>> OfferingsAsync(Guid? teacherUserId, IReadOnlyCollection<Guid>? departmentIds, CancellationToken ct = default);
    Task<CardOffering?> OfferingAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<CardPerson>> StudentsAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default);
    /// <summary>Printed cards (not the codes for right now) that have not been taken back.</summary>
    Task<List<SignInCard>> CardsAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct = default);
    Task<List<SignInCard>> OneTimeAsync(Guid userId, CancellationToken ct = default);
    Task<SignInCard?> ByHashAsync(string codeHash, CancellationToken ct = default);
    Task<List<CardSignInWindow>> WindowsAsync(IReadOnlyCollection<Guid> offeringIds, CancellationToken ct = default);
    /// <summary>Whether one of the student's present courses is open for signing in with cards.</summary>
    Task<bool> OpenForAsync(Guid userId, DateTime now, CancellationToken ct = default);
    Task<IReadOnlyList<Guid>> ParentsAsync(Guid studentProfileId, CancellationToken ct = default);
    void Add(object entity);
    Task SaveAsync(CancellationToken ct = default);
}

/// <summary>
/// Plan M19.14 — signing in with a QR code, for students too young for passwords. A teacher prints a card for each student of a
/// course. A card works only while a teacher of one of the student's courses has opened signing in with cards (for some minutes);
/// admins can make cards that work at any time. A student who forgot their password gets a code for right now: it works once,
/// within ten minutes. Only students' accounts, never with two-factor sign-in, and not where the school requires single sign-on.
/// Codes are random and only their hash is kept; a new card replaces the old one.
/// </summary>
public sealed class CardSignInService(ICardSignInStore store, IActivityStore people, IAuthService auth, IUserRepository users, ISsoLoginPolicy? sso = null,
    INotificationService? notifications = null, IAuditService? audit = null, IConfiguration? config = null, ILogger<CardSignInService>? logger = null)
{
    public const int OneTimeMinutes = 10;
    public const int MaxOpenMinutes = 8 * 60;
    public const int MaxDays = 400;
    /// <summary>No 0/O, 1/I/L: the code can also be typed.</summary>
    private const string Alphabet = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";
    private const int CodeLength = 12;

    private bool Enabled => config?.GetValue("CardSignIn:Enabled", true) ?? true;

    public static string NewCode() => RandomNumberGenerator.GetString(Alphabet, CodeLength);
    /// <summary>"ABCD-EFGH-JKMN", as printed.</summary>
    public static string Show(string code) => string.Join('-', code.Chunk(4).Select(c => new string(c)));
    public static string? Normalize(string? code)
    {
        var c = new string((code ?? "").ToUpperInvariant().Where(char.IsAsciiLetterOrDigit).ToArray());
        return c.Length == CodeLength && c.All(Alphabet.Contains) ? c : null;
    }
    private static string Hash(string code) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("card:" + code))).ToLowerInvariant();

    // ── Teachers and admins ──────────────────────────────────────────────────

    private async Task<bool> MayAsync(ActivityActor a, CardOffering o, CancellationToken ct)
    {
        if (a.TenantId is { } t && o.TenantId is { } own && t != own) return false;
        return a.Role switch
        {
            "SuperAdmin" => true,
            "Faculty" => o.TeacherUserId == a.UserId,
            "Admin" => (await people.DepartmentsOfAsync(a.UserId, a.Role, ct)).Contains(o.DepartmentId),
            _ => false
        };
    }

    private async Task<(CardOffering? Offering, string? Error)> OpenAsync(ActivityActor a, Guid offeringId, CancellationToken ct)
        => !Enabled ? (null, "Signing in with cards is switched off on this server.")
            : await store.OfferingAsync(offeringId, ct) is { } o && await MayAsync(a, o, ct) ? (o, null) : (null, "Course not found.");

    public async Task<ActivityResult<IReadOnlyList<CardCourseDto>>> CoursesAsync(ActivityActor a, DateTime now, CancellationToken ct = default)
    {
        if (a.Role is not ("SuperAdmin" or "Admin" or "Faculty")) return ActivityResult<IReadOnlyList<CardCourseDto>>.Forbidden("Teachers and admins make sign-in cards.");
        if (!Enabled) return ActivityResult<IReadOnlyList<CardCourseDto>>.Forbidden("Signing in with cards is switched off on this server.");
        var courses = (await store.OfferingsAsync(a.Role == "Faculty" ? a.UserId : null, a.Role == "Admin" ? await people.DepartmentsOfAsync(a.UserId, a.Role, ct) : null, ct))
            .Where(o => a.TenantId is null || o.TenantId is null || o.TenantId == a.TenantId).ToList();
        var ids = courses.Select(c => c.Id).ToList();
        var students = (await store.StudentsAsync(ids, ct)).ToLookup(s => s.OfferingId);
        var cards = (await store.CardsAsync(students.SelectMany(g => g).Select(s => s.UserId).Distinct().ToList(), ct)).Where(c => c.IsActive(now)).Select(c => c.UserId).ToHashSet();
        var open = (await store.WindowsAsync(ids, ct)).ToDictionary(w => w.CourseOfferingId, w => w.OpenUntil);
        return ActivityResult<IReadOnlyList<CardCourseDto>>.Success(courses.Select(c => Dto(c, students[c.Id].ToList(), cards, open, now)).ToList());
    }

    private static CardCourseDto Dto(CardOffering c, IReadOnlyList<CardPerson> students, IReadOnlySet<Guid> withCard, IReadOnlyDictionary<Guid, DateTime> open, DateTime now)
        => new(c.Id, c.Name, students.Count, students.Count(s => withCard.Contains(s.UserId)), open.TryGetValue(c.Id, out var until) && until > now ? until : null);

    public async Task<ActivityResult<CardCourseDetailDto>> CourseAsync(ActivityActor a, Guid offeringId, DateTime now, CancellationToken ct = default)
    {
        var (o, error) = await OpenAsync(a, offeringId, ct);
        if (error is not null) return ActivityResult<CardCourseDetailDto>.NotFound(error);
        var students = await store.StudentsAsync([offeringId], ct);
        var cards = (await store.CardsAsync(students.Select(s => s.UserId).ToList(), ct)).Where(c => c.IsActive(now)).GroupBy(c => c.UserId).ToDictionary(g => g.Key, g => g.MaxBy(c => c.CreatedAt)!);
        var open = (await store.WindowsAsync([offeringId], ct)).ToDictionary(w => w.CourseOfferingId, w => w.OpenUntil);
        return ActivityResult<CardCourseDetailDto>.Success(new CardCourseDetailDto(Dto(o!, students, cards.Keys.ToHashSet(), open, now),
            students.OrderBy(s => s.Name, StringComparer.CurrentCulture).Select(s =>
            {
                var c = cards.GetValueOrDefault(s.UserId);
                return new CardStudentDto(s.StudentProfileId, s.Name, s.RegistrationNumber, c is not null, c?.LessonsOnly ?? false, c?.ExpiresAt, c?.LastUsedAt, s.TwoFactor);
            }).ToList(), a.Role != "Faculty"));
    }

    /// <summary>New cards for the course's students (or some of them); their earlier cards stop working.</summary>
    public async Task<ActivityResult<MadeCardsDto>> MakeAsync(ActivityActor a, Guid offeringId, MakeCardsRequest r, DateTime now, CancellationToken ct = default)
    {
        var (o, error) = await OpenAsync(a, offeringId, ct);
        if (error is not null) return ActivityResult<MadeCardsDto>.NotFound(error);
        if (r.Days is < 1 or > MaxDays) return ActivityResult<MadeCardsDto>.Invalid($"Cards work for 1 to {MaxDays} days.");
        if (r.AnyTime && a.Role == "Faculty") return ActivityResult<MadeCardsDto>.Forbidden("Only admins make cards that work at any time.");
        var chosen = await store.StudentsAsync([offeringId], ct);
        if (r.StudentProfileIds is { Count: > 0 } ids)
        {
            chosen = chosen.Where(s => ids.Contains(s.StudentProfileId)).ToList();
            if (chosen.Count != ids.Distinct().Count()) return ActivityResult<MadeCardsDto>.Invalid("One of the students is not in this course.");
        }
        var fit = chosen.Where(s => !s.TwoFactor).OrderBy(s => s.Name, StringComparer.CurrentCulture).ToList();
        if (fit.Count == 0) return ActivityResult<MadeCardsDto>.Invalid("There are no students who can use a card.");
        foreach (var old in await store.CardsAsync(fit.Select(s => s.UserId).ToList(), ct)) old.Revoke(now);
        var made = new List<MadeCardDto>();
        foreach (var s in fit)
        {
            var code = NewCode();
            var card = new SignInCard(s.UserId, Hash(code), oneTime: false, lessonsOnly: !r.AnyTime, now.AddDays(r.Days), a.UserId);
            store.Add(card);
            made.Add(new MadeCardDto(s.StudentProfileId, s.Name, s.RegistrationNumber, Show(code), card.ExpiresAt, card.LessonsOnly));
        }
        await store.SaveAsync(ct);
        await LogAsync("SignInCardsMade", "CourseOffering", offeringId, a, new { cards = made.Count, r.Days, r.AnyTime }, ct);
        foreach (var s in fit)
            await TellAsync([.. await store.ParentsAsync(s.StudentProfileId, ct), s.UserId], $"Sign-in card for {s.Name}", "The school made a card to sign in to EduSphere without a password. Tell the school if it is lost: a new card stops the old one.", ct);
        return ActivityResult<MadeCardsDto>.Success(new MadeCardsDto(o!.Name, made, chosen.Count - fit.Count), 201);
    }

    /// <summary>A code for a student of the course that works once, within ten minutes.</summary>
    public async Task<ActivityResult<MadeCardDto>> OneTimeAsync(ActivityActor a, Guid offeringId, Guid studentProfileId, DateTime now, CancellationToken ct = default)
    {
        var (_, error) = await OpenAsync(a, offeringId, ct);
        if (error is not null) return ActivityResult<MadeCardDto>.NotFound(error);
        if ((await store.StudentsAsync([offeringId], ct)).FirstOrDefault(s => s.StudentProfileId == studentProfileId) is not { } s) return ActivityResult<MadeCardDto>.NotFound("The student is not in this course.");
        if (s.TwoFactor) return ActivityResult<MadeCardDto>.Invalid("This account signs in with an authenticator code, so it cannot use a card.");
        foreach (var old in await store.OneTimeAsync(s.UserId, ct)) old.Revoke(now);
        var code = NewCode();
        var card = new SignInCard(s.UserId, Hash(code), oneTime: true, lessonsOnly: false, now.AddMinutes(OneTimeMinutes), a.UserId);
        store.Add(card);
        await store.SaveAsync(ct);
        await LogAsync("SignInCodeMade", "User", s.UserId, a, new { minutes = OneTimeMinutes }, ct);
        return ActivityResult<MadeCardDto>.Success(new MadeCardDto(s.StudentProfileId, s.Name, s.RegistrationNumber, Show(code), card.ExpiresAt, false), 201);
    }

    /// <summary>A lost card: it stops working.</summary>
    public async Task<ActivityResult<bool>> StopAsync(ActivityActor a, Guid offeringId, Guid studentProfileId, DateTime now, CancellationToken ct = default)
    {
        var (_, error) = await OpenAsync(a, offeringId, ct);
        if (error is not null) return ActivityResult<bool>.NotFound(error);
        if ((await store.StudentsAsync([offeringId], ct)).FirstOrDefault(s => s.StudentProfileId == studentProfileId) is not { } s) return ActivityResult<bool>.NotFound("The student is not in this course.");
        foreach (var c in await store.CardsAsync([s.UserId], ct)) c.Revoke(now);
        foreach (var c in await store.OneTimeAsync(s.UserId, ct)) c.Revoke(now);
        await store.SaveAsync(ct);
        await LogAsync("SignInCardStopped", "User", s.UserId, a, null, ct);
        return ActivityResult<bool>.Success(true);
    }

    /// <summary>Opens signing in with cards for the course's students for some minutes (0 closes it).</summary>
    public async Task<ActivityResult<CardCourseDetailDto>> OpenWindowAsync(ActivityActor a, Guid offeringId, OpenCardSignInRequest r, DateTime now, CancellationToken ct = default)
    {
        var (_, error) = await OpenAsync(a, offeringId, ct);
        if (error is not null) return ActivityResult<CardCourseDetailDto>.NotFound(error);
        if (r.Minutes is < 0 or > MaxOpenMinutes) return ActivityResult<CardCourseDetailDto>.Invalid("Open it for up to 8 hours.");
        if ((await store.WindowsAsync([offeringId], ct)).FirstOrDefault() is { } window) window.Set(a.UserId, now.AddMinutes(r.Minutes));
        else store.Add(new CardSignInWindow(offeringId, a.UserId, now.AddMinutes(r.Minutes)));
        await store.SaveAsync(ct);
        return await CourseAsync(a, offeringId, now, ct);
    }

    // ── Signing in ───────────────────────────────────────────────────────────

    /// <summary>The session of the student the code belongs to, or why not (<paramref name="r"/> is only told when the code is genuine).</summary>
    public async Task<(LoginResult? Login, string? Error)> SignInAsync(CardSignInRequest r, string? ip, DateTime now, CancellationToken ct = default)
    {
        const string wrong = "This card or code does not work (any more). Ask your teacher for a new one.";
        if (!Enabled || Normalize(r.Code) is not { } code || await store.ByHashAsync(Hash(code), ct) is not { } card || !card.IsActive(now)) return (null, wrong);
        if (await users.GetByIdAsync(card.UserId, ct) is not { IsActive: true } user || user.Role?.Name != "Student" || user.MfaIsEnabled) return (null, wrong);
        if (card.LessonsOnly && !await store.OpenForAsync(card.UserId, now, ct)) return (null, "Cards work during lessons only. Ask your teacher to open signing in with cards.");
        if (sso is not null && await sso.IsPasswordLoginBlockedAsync(user, ct)) return (null, "Your school requires single sign-on, so cards cannot be used.");
        card.Used(now); // first: a code that works once cannot be used twice at the same moment (the row's version decides)
        await store.SaveAsync(ct);
        return (await auth.ExternalLoginAsync(card.UserId, "Card", mfaCode: null, mfaSatisfiedExternally: false, ip, r.DeviceInfo, ct), null);
    }

    private async Task TellAsync(IReadOnlyList<Guid> userIds, string title, string body, CancellationToken ct)
    {
        if (notifications is null) return;
        try { await notifications.SendSystemAsync(title, body, NotificationType.System, userIds.Distinct().ToList(), ct); }
        catch (Exception ex) when (ex is not OperationCanceledException) { logger?.LogWarning(ex, "A sign-in card notification could not be sent."); }
    }

    private async Task LogAsync(string action, string entity, Guid id, ActivityActor a, object? values, CancellationToken ct)
    {
        if (audit is null) return;
        await audit.LogAsync(new AuditLog(action, entity, id.ToString(), actorUserId: a.UserId, newValuesJson: values is null ? null : JsonSerializer.Serialize(values)), ct);
    }
}
