using Tabsan.EduSphere.Application.DTOs.Notifications;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Application.Medical;
using Tabsan.EduSphere.Domain.Medical;
using Tabsan.EduSphere.Domain.Notifications;

namespace Tabsan.EduSphere.UnitTests;

/// <summary>
/// Medical records (Plan M19.4): admins keep the whole record of their school's students; teachers see only alerts for the
/// students they teach; parents see their own children's and add to it (marked until the school checks it) but cannot change
/// what the school has checked; sick-bay visits and expiring medicines are told to the family once.
/// </summary>
public class MedicalRecordTests
{
    private static readonly DateTime Now = new(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Guid School = Guid.NewGuid(), OtherSchool = Guid.NewGuid();
    private static readonly Guid AdminId = Guid.NewGuid(), TeacherId = Guid.NewGuid(), MumId = Guid.NewGuid();
    private static readonly Guid Ali = Guid.NewGuid(), Zoya = Guid.NewGuid(), Bilal = Guid.NewGuid();

    private static MedicalActor Admin(Guid? school = null) => new(AdminId, "Admin", school ?? School);
    private static MedicalActor Teacher() => new(TeacherId, "Faculty", School);
    private static MedicalActor Mum() => new(MumId, "Parent", School);

    private sealed class Store : IMedicalStore
    {
        public readonly List<MedicalCondition> Conditions = [];
        public readonly List<StudentMedication> Medicines = [];
        public readonly List<MedicalProfile> Profiles = [];
        public readonly List<SickBayVisit> Visits = [];
        private readonly Dictionary<Guid, MedicalStudent> _students = new()
        {
            [Ali] = new(Ali, Guid.NewGuid(), "Ali Raza", "S-001", School),
            [Zoya] = new(Zoya, Guid.NewGuid(), "Zoya Raza", "S-002", School),
            [Bilal] = new(Bilal, Guid.NewGuid(), "Bilal Khan", "S-003", OtherSchool)
        };

        public Task<IReadOnlyDictionary<Guid, MedicalStudent>> StudentsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, MedicalStudent>>(_students.Where(s => ids.Contains(s.Key)).ToDictionary(s => s.Key, s => s.Value));
        public Task<IReadOnlyList<MedicalStudent>> SearchStudentsAsync(Guid? tenantId, string query, int take, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<MedicalStudent>>(_students.Values.Where(s => (tenantId is null || s.TenantId == tenantId) && s.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList());
        public Task<IReadOnlyList<Guid>> StudentsWithRecordsAsync(Guid? tenantId, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<Guid>>(Conditions.Select(c => c.StudentProfileId).Concat(Medicines.Select(m => m.StudentProfileId)).Distinct()
                .Where(id => tenantId is null || _students[id].TenantId == tenantId).ToList());
        public Task<IReadOnlyList<Guid>> ChildrenOfAsync(Guid parentUserId, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<Guid>>(parentUserId == MumId ? [Ali, Zoya] : []);
        public Task<IReadOnlyList<Guid>> StudentsTaughtByAsync(Guid facultyUserId, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<Guid>>(facultyUserId == TeacherId ? [Ali] : []);
        public Task<IReadOnlyList<Guid>> ParentUserIdsAsync(Guid id, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<Guid>>(id == Ali || id == Zoya ? [MumId] : []);
        public Task<List<MedicalCondition>> ConditionsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
            => Task.FromResult(Conditions.Where(c => ids.Contains(c.StudentProfileId)).ToList());
        public Task<List<StudentMedication>> MedicationsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
            => Task.FromResult(Medicines.Where(m => ids.Contains(m.StudentProfileId)).ToList());
        public Task<MedicalProfile?> ProfileAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Profiles.FirstOrDefault(p => p.StudentProfileId == id));
        public Task<List<SickBayVisit>> VisitsAsync(Guid id, int take, CancellationToken ct = default)
            => Task.FromResult(Visits.Where(v => v.StudentProfileId == id).OrderByDescending(v => v.VisitedAt).Take(take).ToList());
        public Task<MedicalCondition?> ConditionAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Conditions.FirstOrDefault(c => c.Id == id));
        public Task<StudentMedication?> MedicationAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Medicines.FirstOrDefault(m => m.Id == id));
        public Task<List<StudentMedication>> ExpiringToTellAsync(DateTime until, CancellationToken ct = default)
            => Task.FromResult(Medicines.Where(m => m.HeldAtSchool && m.ExpiresOn <= until && m.ExpiryNotifiedAt == null).ToList());
        public Task<IReadOnlyDictionary<Guid, string>> NamesAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, string>>(ids.ToDictionary(i => i, i => i == AdminId ? "Mrs Admin" : "Someone"));
        public void Add(object entity)
        {
            switch (entity)
            {
                case MedicalCondition c: Conditions.Add(c); break;
                case StudentMedication m: Medicines.Add(m); break;
                case MedicalProfile p: Profiles.Add(p); break;
                case SickBayVisit v: Visits.Add(v); break;
            }
        }
        public void Remove(object entity)
        {
            if (entity is MedicalCondition c) Conditions.Remove(c);
            if (entity is StudentMedication m) Medicines.Remove(m);
        }
        public Task SaveAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class Notifications : INotificationService
    {
        public readonly List<(string Title, string Body, NotificationType Type, IReadOnlyList<Guid> To)> Sent = [];
        public Task<Guid> SendSystemAsync(string title, string body, NotificationType type, IReadOnlyList<Guid> to, CancellationToken ct = default)
        { Sent.Add((title, body, type, to)); return Task.FromResult(Guid.NewGuid()); }
        public Task<Guid> SendAsync(SendNotificationRequest request, Guid senderUserId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> DeactivateAsync(Guid notificationId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<NotificationResponse>> GetInboxAsync(Guid userId, bool unreadOnly = false, int page = 1, int pageSize = 20, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<NotificationBadgeResponse> GetBadgeAsync(Guid userId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> MarkReadAsync(Guid notificationId, Guid userId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task MarkAllReadAsync(Guid userId, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private static (Store Store, Notifications Sent, MedicalRecordService Service) World()
    {
        var store = new Store();
        var sent = new Notifications();
        return (store, sent, new MedicalRecordService(store, sent));
    }

    private static SaveConditionRequest Peanuts(string? plan = "Give the adrenaline pen in the thigh, call 1122, then the family.")
        => new("Allergy", "Peanut allergy", "LifeThreatening", "Swelling, hives, trouble breathing", plan, null);

    [Fact]
    public async Task Admins_keep_the_record_and_teachers_see_only_the_alerts_of_students_they_teach()
    {
        var (_, _, service) = World();
        Assert.Equal("Say what staff should do for a severe or life-threatening condition.", (await service.SaveConditionAsync(Admin(), Ali, null, Peanuts(null), Now)).Error);
        var record = (await service.SaveConditionAsync(Admin(), Ali, null, Peanuts(), Now)).Value!;
        var allergy = Assert.Single(record.Conditions);
        Assert.True(allergy.Checked);
        Assert.False(allergy.FromParent);
        await service.SaveMedicationAsync(Admin(), Ali, null, new SaveMedicationRequest("Adrenaline pen", "0.3 mg", "In the thigh for anaphylaxis", true, Now.AddDays(200)), Now);
        await service.SaveConditionAsync(Admin(), Zoya, null, new SaveConditionRequest("Condition", "Short-sighted", "Mild", null, null, null), Now);

        // Teachers: no record, only alerts for the students they teach (Ali, not Zoya); a mild condition is not an alert.
        Assert.Equal(403, (await service.RecordAsync(Teacher(), Ali, Now)).Status);
        var alert = Assert.Single((await service.AlertsAsync(Teacher())).Value!);
        Assert.Equal(("Ali Raza", "Peanut allergy", "LifeThreatening"), (alert.Student, alert.Alerts[0].Name, alert.Alerts[0].Severity));
        Assert.Equal(new[] { "Adrenaline pen (0.3 mg)" }, alert.MedicinesAtSchool);
        Assert.Empty(await service.AlertsForAsync([Zoya]));

        // Another school's admin cannot open it; students cannot either.
        Assert.Equal(404, (await service.RecordAsync(Admin(OtherSchool), Ali, Now)).Status);
        Assert.Equal(404, (await service.RecordAsync(new MedicalActor(Guid.NewGuid(), "Student", School), Ali, Now)).Status);

        var overview = (await service.OverviewAsync(Admin(), null, Now)).Value!;
        Assert.Equal("Ali Raza", overview.Students[0].Name);
        Assert.Equal("LifeThreatening", overview.Students[0].TopSeverity);
        Assert.Equal(2, overview.Students.Count);
        Assert.Equal("Bilal Khan", Assert.Single((await service.OverviewAsync(new MedicalActor(AdminId, "SuperAdmin", null), "Bilal", Now)).Value!.Students).Name);
    }

    [Fact]
    public async Task Parents_add_to_their_childs_record_until_the_school_checks_it()
    {
        var (store, _, service) = World();
        await service.SaveConditionAsync(Admin(), Ali, null, new SaveConditionRequest("Condition", "Asthma", "Moderate", null, "Inhaler, sit upright", null), Now);
        var schoolEntry = store.Conditions.Single();

        var added = (await service.SaveConditionAsync(Mum(), Ali, null, new SaveConditionRequest("Allergy", "Bee stings", "Moderate", "Swelling", "Antihistamine", null), Now)).Value!;
        var bees = added.Conditions.Single(c => c.Name == "Bee stings");
        Assert.True(bees.FromParent);
        Assert.False(bees.Checked);
        Assert.True(bees.CanEdit);
        Assert.False(added.Conditions.Single(c => c.Name == "Asthma").CanEdit);
        Assert.False(added.IsStaff);

        // What the school checked is the school's to change.
        Assert.Equal(403, (await service.SaveConditionAsync(Mum(), Ali, schoolEntry.Id, new SaveConditionRequest("Condition", "None", "Mild", null, null, null), Now)).Status);
        Assert.Equal(403, (await service.RemoveConditionAsync(Mum(), Ali, schoolEntry.Id, Now)).Status);
        Assert.True((await service.SaveConditionAsync(Mum(), Ali, bees.Id, new SaveConditionRequest("Allergy", "Bee and wasp stings", "Moderate", null, "Antihistamine", null), Now)).Ok);
        // Another family's child is not hers.
        Assert.Equal(404, (await service.SaveConditionAsync(Mum(), Bilal, null, Peanuts(), Now)).Status);

        Assert.Equal(403, (await service.CheckAsync(Mum(), Ali, bees.Id, Now)).Status);
        var overview = (await service.OverviewAsync(Admin(), null, Now)).Value!;
        Assert.True(overview.Students.Single().ToCheck);
        var checkedRecord = (await service.CheckAsync(Admin(), Ali, bees.Id, Now)).Value!;
        Assert.True(checkedRecord.Conditions.Single(c => c.Name == "Bee and wasp stings").Checked);
        Assert.False((await service.RecordAsync(Mum(), Ali, Now)).Value!.Conditions.Single(c => c.Name == "Bee and wasp stings").CanEdit);

        var doctor = (await service.SaveProfileAsync(Mum(), Ali, new SaveMedicalProfileRequest("Dr Saeed", "042-111-222", null), Now)).Value!;
        Assert.Equal(("Dr Saeed", "042-111-222"), (doctor.DoctorName, doctor.DoctorPhone));
    }

    [Fact]
    public async Task Sick_bay_visits_and_medicines_running_out_are_told_to_the_family()
    {
        var (store, sent, service) = World();
        Assert.Equal(403, (await service.RecordVisitAsync(Mum(), Ali, new RecordSickBayRequest(null, "Headache", null, "ReturnedToClass"), Now)).Status);
        var record = (await service.RecordVisitAsync(Admin(), Ali, new RecordSickBayRequest(Now.AddMinutes(-20), "Headache", "Water and a rest", "RestedThenReturned"), Now)).Value!;
        var visit = Assert.Single(record.Visits);
        Assert.Equal(1, visit.ParentsTold);
        var told = Assert.Single(sent.Sent);
        Assert.Equal((NotificationType.Health, "Ali Raza visited the sick bay"), (told.Type, told.Title));
        Assert.Contains("rested and then went back to class", told.Body);
        Assert.Equal(new[] { MumId }, told.To);

        await service.SaveMedicationAsync(Admin(), Ali, null, new SaveMedicationRequest("Inhaler", null, null, true, Now.AddDays(10)), Now);
        await service.SaveMedicationAsync(Admin(), Zoya, null, new SaveMedicationRequest("Inhaler", null, null, true, Now.AddDays(40)), Now);
        await service.SaveMedicationAsync(Admin(), Zoya, null, new SaveMedicationRequest("Vitamins", null, null, false, Now.AddDays(3)), Now);
        Assert.Equal(1, await service.NotifyExpiringAsync(Now));
        Assert.Equal(0, await service.NotifyExpiringAsync(Now.AddHours(1)));
        Assert.Contains(sent.Sent, s => s.Title == "Ali Raza's Inhaler at school expires soon");

        // A new date (a new supply) is told again when it, too, runs out.
        var inhaler = store.Medicines.First(m => m.StudentProfileId == Ali);
        await service.SaveMedicationAsync(Admin(), Ali, inhaler.Id, new SaveMedicationRequest("Inhaler", null, null, true, Now.AddDays(12)), Now);
        Assert.Equal(1, await service.NotifyExpiringAsync(Now));

        var expiring = (await service.OverviewAsync(Admin(), null, Now)).Value!.Expiring;
        Assert.Equal(new[] { "Inhaler" }, expiring.Select(e => e.Name));
    }
}
