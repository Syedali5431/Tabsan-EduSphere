using Tabsan.EduSphere.Application.Community;
using Tabsan.EduSphere.Domain.Community;
using Tabsan.EduSphere.Domain.Notifications;

namespace Tabsan.EduSphere.UnitTests;

/// <summary>
/// Excursions (Plan M19.5): planning for one's own event, the approval steps in order (never by the proposer, each by someone
/// different), families asked once approved, consent and payment in one step (bank transfer reference or at the office),
/// payments confirmed or waived by the office, the roll of cleared students only, and cancelling.
/// </summary>
public partial class CommunityTests
{
    private static readonly Guid SuperId = Guid.NewGuid(), OtherAdminId = Guid.NewGuid();

    private static CommunityMember Super() => new(SuperId, "SuperAdmin", "Head", null, null, Set(), Set(), Set(), [], Set());
    private static CommunityMember OtherAdmin() => new(OtherAdminId, "Admin", "Mr Deputy", School, null, Set(), Set(), Set(), [], Set());

    private sealed class Trips : IExcursionStore
    {
        public readonly List<Excursion> Excursions = [];
        public readonly List<ExcursionApproval> Approvals = [];
        public readonly List<ExcursionPermission> Places = [];

        public Task<List<Excursion>> ExcursionsAsync(Guid? tenantId, CancellationToken ct = default) => Task.FromResult(Excursions.ToList());
        public Task<Excursion?> ExcursionAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Excursions.FirstOrDefault(x => x.Id == id));
        public Task<bool> EventHasExcursionAsync(Guid eventId, CancellationToken ct = default) => Task.FromResult(Excursions.Any(x => x.EventId == eventId));
        public Task<List<ExcursionApproval>> ApprovalsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
            => Task.FromResult(Approvals.Where(a => ids.Contains(a.ExcursionId)).OrderBy(a => a.Order).ToList());
        public Task<List<ExcursionPermission>> PermissionsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
            => Task.FromResult(Places.Where(p => ids.Contains(p.ExcursionId)).ToList());
        public Task<ExcursionPermission?> PermissionAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Places.FirstOrDefault(p => p.Id == id));
        public Task<IReadOnlyList<Guid>> ApproverUserIdsAsync(Guid? tenantId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Guid>>([AdminId, OtherAdminId]);
        public Task<IReadOnlyList<(Guid ParentUserId, string Name, Guid StudentProfileId)>> ParentsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
        {
            var all = new List<(Guid, string, Guid)> { (MumId, "Mrs Raza", AliProfile), (DadId, "Mr Raza", AliProfile), (MumId, "Mrs Raza", ZoyaProfile) };
            return Task.FromResult<IReadOnlyList<(Guid, string, Guid)>>(all.Where(p => ids.Contains(p.Item3)).ToList());
        }
        public Task<IReadOnlyDictionary<Guid, string>> StudentNamesAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, string>>(ids.ToDictionary(i => i, _ => "Former student"));
        public void Add(object entity)
        {
            switch (entity)
            {
                case Excursion x: Excursions.Add(x); break;
                case ExcursionApproval a: Approvals.Add(a); break;
                case ExcursionPermission p: Places.Add(p); break;
            }
        }
        public void Remove(object entity) { if (entity is ExcursionApproval a) Approvals.Remove(a); }
        public Task SaveAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    /// <summary>A Class 7 maths trip (Ali's class) by the teacher, for students and parents, a week away.</summary>
    private static (Trips Trips, Notifications Sent, ExcursionService Service, SchoolEvent Event) TripWorld()
    {
        var (store, sent, _) = World();
        var e = new SchoolEvent(TeacherId, "Science museum", Now.AddDays(7), Now.AddDays(7).AddHours(6), false);
        e.SetAudience(School, Gulberg, Class7, Maths7, AudienceRoles.Students | AudienceRoles.Parents);
        e.Edit("Science museum", "A day at the museum.", "Lahore Museum", EventCategory.Excursion);
        e.Publish();
        store.Events.Add(e);
        var trips = new Trips();
        return (trips, sent, new ExcursionService(trips, store, notifications: sent), e);
    }

    private static SaveExcursionRequest Plan(Guid eventId, decimal cost = 500m, string? risk = "Road travel: licensed coach with seatbelts; 1 adult per 10 students.")
        => new(eventId, "See the physics gallery and link it to our forces topic.", risk, "School coach", "Mr Siddiqui and two parents (1:10)", cost, Now.AddDays(5), null);

    private static async Task<Guid> ApprovedTrip(ExcursionService service, SchoolEvent e, decimal cost = 500m)
    {
        var id = (await service.SaveAsync(Teacher(), null, Plan(e.Id, cost))).Value!.Excursion.Id;
        Assert.True((await service.SubmitAsync(Teacher(), id, Now)).Ok);
        Assert.True((await service.DecideAsync(Admin(), id, new DecideExcursionRequest(true, null), Now)).Ok);
        Assert.True((await service.DecideAsync(Super(), id, new DecideExcursionRequest(true, "Enjoy"), Now)).Ok);
        return id;
    }

    [Fact]
    public async Task Excursion_goes_through_each_approval_step_by_different_people_then_asks_the_families()
    {
        var (trips, sent, service, e) = TripWorld();

        // A teacher plans for their own event only; the risk assessment is needed to send it.
        Assert.Contains(e.Id, (await service.EventOptionsAsync(Teacher(), Now)).Value!.Select(o => o.EventId));
        var draft = (await service.SaveAsync(Teacher(), null, Plan(e.Id, risk: null))).Value!.Excursion;
        Assert.False(draft.CanSubmit);
        Assert.Equal("Fill in the risk assessment before sending the excursion for approval.", (await service.SubmitAsync(Teacher(), draft.Id, Now)).Error);
        Assert.Equal(409, (await service.SaveAsync(Admin(), null, Plan(e.Id))).Status);
        Assert.True((await service.SaveAsync(Teacher(), draft.Id, Plan(e.Id))).Ok);

        var submitted = (await service.SubmitAsync(Teacher(), draft.Id, Now)).Value!.Excursion;
        Assert.Equal("AwaitingApproval", submitted.Status);
        Assert.Equal(new[] { "Head of department", "Principal" }, submitted.Approvals.Select(a => a.Step));
        Assert.Equal("Head of department", submitted.WaitingFor);
        Assert.Contains(sent.Sent, s => s.Type == NotificationType.Excursions && s.To.Contains(AdminId) && s.Title.Contains("to approve"));

        // The teacher cannot approve; a "no" needs a reason.
        Assert.Equal(403, (await service.DecideAsync(Teacher(), draft.Id, new DecideExcursionRequest(true, null), Now)).Status);
        Assert.Equal("Say why the excursion is not approved.", (await service.DecideAsync(Admin(), draft.Id, new DecideExcursionRequest(false, null), Now)).Error);

        // Step 1 by the admin; the same admin cannot also decide step 2.
        Assert.Equal("Principal", (await service.DecideAsync(Admin(), draft.Id, new DecideExcursionRequest(true, null), Now)).Value!.Excursion.WaitingFor);
        Assert.Equal("You approved an earlier step: someone else decides this one.",
            (await service.DecideAsync(Admin(), draft.Id, new DecideExcursionRequest(true, null), Now)).Error);
        Assert.Empty(trips.Places);

        var approved = (await service.DecideAsync(Super(), draft.Id, new DecideExcursionRequest(true, null), Now)).Value!;
        Assert.Equal("Approved", approved.Excursion.Status);
        Assert.Equal(new[] { AliProfile }, approved.Rows.Select(r => r.StudentProfileId));
        Assert.Equal("Unpaid", approved.Rows[0].Payment);
        var asked = sent.Sent.Single(s => s.Title == "Consent needed: Science museum");
        Assert.Equal(new[] { MumId, DadId }, asked.To.OrderBy(i => i == MumId ? 0 : 1));
        Assert.Contains("School › Excursions", asked.Body);
        Assert.Contains(sent.Sent, s => s.To.Contains(TeacherId) && s.Title == "Excursion approved: Science museum");
    }

    [Fact]
    public async Task Rejected_excursion_goes_back_to_the_teacher_and_starts_again_when_resent()
    {
        var (_, sent, service, e) = TripWorld();
        var id = (await service.SaveAsync(Teacher(), null, Plan(e.Id))).Value!.Excursion.Id;
        await service.SubmitAsync(Teacher(), id, Now);
        var rejected = (await service.DecideAsync(Admin(), id, new DecideExcursionRequest(false, "Add a first-aider to the staff list."), Now)).Value!.Excursion;
        Assert.Equal("Rejected", rejected.Status);
        Assert.Equal("Add a first-aider to the staff list.", rejected.DecisionNote);
        Assert.True(rejected.CanEdit);
        Assert.Contains(sent.Sent, s => s.To.Contains(TeacherId) && s.Body.Contains("first-aider"));

        Assert.Equal("Draft", (await service.SaveAsync(Teacher(), id, Plan(e.Id))).Value!.Excursion.Status);
        var again = (await service.SubmitAsync(Teacher(), id, Now)).Value!.Excursion;
        Assert.All(again.Approvals, a => Assert.Equal("Pending", a.Decision));
        Assert.Equal(2, again.Approvals.Count);
    }

    [Fact]
    public async Task Parents_give_consent_and_pay_in_one_step_and_only_cleared_students_go_on_the_roll()
    {
        var (_, _, service, e) = TripWorld();
        var id = await ApprovedTrip(service, e);

        // Mum sees Ali's trip (not Zoya's: her class is not going).
        var mine = (await service.FamilyAsync(Mum(), Now)).Value!;
        var ali = Assert.Single(mine);
        Assert.Equal(("Ali", "Pending", "Unpaid", true), (ali.Student, ali.Consent, ali.Payment, ali.CanAnswer));
        Assert.Equal(404, (await service.AnswerAsync(Mum(), id, new AnswerExcursionRequest(ZoyaProfile, true, "Mrs Raza", null, true, "AtOffice", null), Now)).Status);

        // Consent needs a signature, the medical details confirmed and how they pay.
        Assert.Equal("Type your full name to sign.", (await service.AnswerAsync(Dad(), id, new AnswerExcursionRequest(AliProfile, true, " ", null, true, "BankTransfer", "X1"), Now)).Error);
        Assert.Equal("Confirm that the school has your child's current medical details.",
            (await service.AnswerAsync(Dad(), id, new AnswerExcursionRequest(AliProfile, true, "Imran Raza", null, false, "BankTransfer", "X1"), Now)).Error);
        Assert.Equal("Enter the bank transfer's reference.", (await service.AnswerAsync(Dad(), id, new AnswerExcursionRequest(AliProfile, true, "Imran Raza", null, true, "BankTransfer", ""), Now)).Error);

        var answered = (await service.AnswerAsync(Dad(), id, new AnswerExcursionRequest(AliProfile, true, "Imran Raza", "He gets travel sick.", true, "BankTransfer", "HBL-2231"), Now)).Value!;
        Assert.Equal(("Given", "ToConfirm", false), (answered.Consent, answered.Payment, answered.Cleared));

        var tracking = (await service.GetAsync(Teacher(), id)).Value!;
        var row = Assert.Single(tracking.Rows);
        Assert.Equal(("Imran Raza", "HBL-2231", "He gets travel sick."), (row.SignedName, row.PaymentReference, row.ParentNote));
        Assert.Equal(1, tracking.Excursion.Counts!.ToConfirm);

        // Not on the roll until the office confirms the payment.
        Assert.Equal("This student is not cleared to go: consent or payment is missing.",
            (await service.MarkAttendanceAsync(Teacher(), row.PermissionId, new MarkExcursionAttendanceRequest(true), Now)).Error);
        var paid = (await service.RecordPaymentAsync(Admin(), row.PermissionId, new RecordExcursionPaymentRequest("Paid", null, null), Now)).Value!;
        Assert.Equal(("Paid", 500m, true), (paid.Payment, paid.AmountPaid, paid.Cleared));
        Assert.True((await service.MarkAttendanceAsync(Teacher(), row.PermissionId, new MarkExcursionAttendanceRequest(true), Now)).Value!.Attended);
        Assert.Equal(500m, (await service.GetAsync(Admin(), id)).Value!.Excursion.Counts!.Collected);

        // Paying at the office: consent given, still to pay.
        var office = (await service.AnswerAsync(Mum(), id, new AnswerExcursionRequest(AliProfile, false, null, null, false, null, null), Now)).Value!;
        Assert.Equal("Declined", office.Consent);
        Assert.Equal("Paid", office.Payment); // a declined trip keeps what was paid (the office refunds it)
    }

    [Fact]
    public async Task Free_excursion_clears_on_consent_and_cancelling_tells_the_families()
    {
        var (_, sent, service, e) = TripWorld();
        var id = await ApprovedTrip(service, e, cost: 0m);
        var answer = (await service.AnswerAsync(Mum(), id, new AnswerExcursionRequest(AliProfile, true, "Ayesha Raza", null, true, null, null), Now)).Value!;
        Assert.Equal(("NotRequired", true), (answer.Payment, answer.Cleared));
        Assert.Null(answer.PaymentInstructions);

        // Answers close when the trip starts.
        Assert.Equal("The excursion has started: contact the school.",
            (await service.AnswerAsync(Mum(), id, new AnswerExcursionRequest(AliProfile, false, null, null, false, null, null), e.StartsAt)).Error);

        var cancelled = (await service.CancelAsync(Teacher(), id, new CancelExcursionRequest("The museum is closed for repairs."))).Value!.Excursion;
        Assert.Equal("Cancelled", cancelled.Status);
        var told = sent.Sent.Single(s => s.Title == "Excursion cancelled: Science museum");
        Assert.Contains(MumId, told.To);
        Assert.Equal("The museum is closed for repairs.", told.Body);
        Assert.False(Assert.Single((await service.FamilyAsync(Mum(), Now)).Value!).CanAnswer);
    }

    [Fact]
    public async Task Reminders_go_to_families_who_have_not_answered_at_most_hourly()
    {
        var (_, sent, service, e) = TripWorld();
        var id = await ApprovedTrip(service, e);
        Assert.Equal(2, (await service.RemindAsync(Teacher(), id, Now)).Value);
        Assert.Equal(409, (await service.RemindAsync(Teacher(), id, Now.AddMinutes(30))).Status);
        await service.AnswerAsync(Mum(), id, new AnswerExcursionRequest(AliProfile, false, null, null, false, null, null), Now);
        Assert.Equal(0, (await service.RemindAsync(Teacher(), id, Now.AddHours(2))).Value);
        Assert.Equal(1, sent.Sent.Count(s => s.Title == "Reminder: Science museum" && s.To.Count > 0));
    }
}
