namespace Tabsan.EduSphere.Application.Interfaces;

/// <summary>What people are told about the installation's licence when they connect or sign in.</summary>
/// <param name="Status">
/// Active, Missing (none was uploaded), Expired, or Invalid (it was changed, or is for another address).
/// </param>
/// <param name="ReadOnly">Nothing can be saved until there is a valid licence.</param>
/// <param name="Message">What to do, in English; null while the licence is active.</param>
public sealed record LicenseNotice(string Status, bool ReadOnly, string? Message)
{
    public const string Active = "Active", Missing = "Missing", Expired = "Expired", Invalid = "Invalid";

    public static LicenseNotice Of(string status, bool enforced) => status == Active
        ? new LicenseNotice(Active, false, null)
        : new LicenseNotice(status, enforced, status switch
        {
            Missing => "This school's server has no EduSphere licence. The school needs to get one.",
            Expired => "The EduSphere licence of this school has expired. The school needs to renew it.",
            _ => "The EduSphere licence of this school is not valid for this server. The school needs to get a new one."
        });
}

public interface ILicenseNotice
{
    /// <param name="host">The address the server was asked at: a licence works only at the address it is for.</param>
    Task<LicenseNotice> CurrentAsync(string? host, CancellationToken ct = default);
}
