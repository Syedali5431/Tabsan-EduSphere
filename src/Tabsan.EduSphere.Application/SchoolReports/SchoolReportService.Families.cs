using System.Text.Json;
using Tabsan.EduSphere.Application.Community;
using Tabsan.EduSphere.Application.Outcomes;
using Tabsan.EduSphere.Domain.Outcomes;
using Tabsan.EduSphere.Domain.SchoolReports;

namespace Tabsan.EduSphere.Application.SchoolReports;

// Putting a report together, publishing it, and what families see.
public sealed partial class SchoolReportService
{
    private static bool IsTotal(string type) => string.Equals(type, "Total", StringComparison.OrdinalIgnoreCase);

    /// <summary>Marks over the most there were, in percent. A "Total" repeats its parts, so it counts only where there is nothing else.</summary>
    private static (decimal Obtained, decimal Max) Sum(IReadOnlyCollection<ReportMark> marks)
    {
        var counted = marks.Any(x => !IsTotal(x.Type)) ? marks.Where(x => !IsTotal(x.Type)).ToList() : marks;
        return (counted.Sum(x => x.Obtained), counted.Sum(x => x.Max));
    }

    private static decimal? Percent((decimal Obtained, decimal Max) sum) => sum.Max <= 0 ? null : Math.Round(100m * sum.Obtained / sum.Max, 1, MidpointRounding.AwayFromZero);

    /// <summary>The grade of a percentage in bands such as [{"From":90,"To":100,"Label":"A+"}]: the highest band it reaches (there are no gaps between 89 and 90).</summary>
    public static string? GradeFor(decimal? percent, string? ranges)
    {
        if (percent is not { } p || string.IsNullOrWhiteSpace(ranges)) return null;
        try
        {
            using var doc = JsonDocument.Parse(ranges);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return null;
            return doc.RootElement.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.Object).Select(e => (From: Number(e, "from"), Label: Text(e, "label")))
                .Where(x => x.From is { } from && from <= p && x.Label is not null).OrderByDescending(x => x.From).Select(x => x.Label).FirstOrDefault();
        }
        catch (JsonException) { return null; }

        static JsonElement? Find(JsonElement e, string name) => e.EnumerateObject().Where(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).Select(x => (JsonElement?)x.Value).FirstOrDefault();
        static decimal? Number(JsonElement e, string name) => Find(e, name) is { ValueKind: JsonValueKind.Number } v && v.TryGetDecimal(out var n) ? n : null;
        static string? Text(JsonElement e, string name) => Find(e, name) is { ValueKind: JsonValueKind.String } v && v.GetString() is { Length: > 0 } s ? s : null;
    }

    /// <summary>The reports as they are now, with everything written so far.</summary>
    private async Task<IReadOnlyDictionary<Guid, ReportContent>> ContentsAsync(RoundData d, IReadOnlyCollection<ReportPerson> students, CancellationToken ct)
    {
        var r = d.Round;
        var ids = students.Select(s => s.StudentProfileId).ToList();
        if (ids.Count == 0) return new Dictionary<Guid, ReportContent>();
        var courses = d.Offerings.SelectMany(o => d.In[o.Id].Select(s => (Student: s, Offering: o))).ToLookup(x => x.Student, x => x.Offering);
        var offerings = ids.SelectMany(s => courses[s]).DistinctBy(o => o.Id).ToList();
        var offeringIds = offerings.Select(o => o.Id).ToList();
        var types = r.Types.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var results = (await store.ResultsAsync(ids, offeringIds, ct)).Where(x => types.Count == 0 || types.Contains(x.Type)).ToLookup(x => (x.StudentProfileId, x.OfferingId));
        var (courseRanges, schoolRanges) = await store.GradeRangesAsync(offerings.Select(o => o.CourseId).Distinct().ToList(), r.InstitutionType, ct);
        var attendance = r.ShowsAttendance ? (await store.AttendanceAsync(ids, r.PeriodFrom, r.PeriodTo, ct)).ToLookup(a => a.StudentProfileId) : null;
        var days = r.ShowsAttendance ? await store.DaysAbsentAsync(ids, r.PeriodFrom, r.PeriodTo, ct) : new Dictionary<Guid, int>();
        var evidence = (r.ShowsOutcomes ? await store.OutcomeResultsAsync(ids, offeringIds, ct) : []).ToLookup(e => (e.StudentProfileId, e.OfferingId));
        var outcomes = r.ShowsOutcomes ? await store.OutcomesAsync(evidence.SelectMany(g => g.Select(e => e.OutcomeId)).Distinct().ToList(), ct) : new Dictionary<Guid, ReportOutcomeInfo>();
        var campuses = await store.CampusesAsync(r.TenantId, ct);
        var school = await store.SchoolNameAsync(r.TenantId, ct);
        var writers = await store.NamesAsync(ids.Select(s => d.Reports.GetValueOrDefault(s)?.GeneralByUserId).Where(u => u is not null).Select(u => u!.Value).Distinct().ToList(), ct);

        return students.ToDictionary(s => s.StudentProfileId, s =>
        {
            var subjects = courses[s.StudentProfileId].OrderBy(o => o.Title, StringComparer.CurrentCulture).Select(o =>
            {
                var marks = results[(s.StudentProfileId, o.Id)].Where(x => x.Max > 0).Select(x => new ReportMark(x.Type, x.Obtained, x.Max)).OrderBy(x => IsTotal(x.Type)).ThenBy(x => x.Type, StringComparer.OrdinalIgnoreCase).ToList();
                var percent = Percent(Sum(marks));
                var w = d.Subjects.GetValueOrDefault((o.Id, s.StudentProfileId));
                return new ReportSubject(o.Id, o.Title, o.Code, o.Teacher, marks, percent, GradeFor(percent, courseRanges.GetValueOrDefault(o.CourseId) ?? schoolRanges),
                    r.AsksRatings ? w?.Effort?.ToString() : null, r.AsksRatings ? w?.Behaviour?.ToString() : null, w?.Comment,
                    evidence[(s.StudentProfileId, o.Id)].GroupBy(e => e.OutcomeId).Where(g => outcomes.ContainsKey(g.Key)).Select(g => OutcomeOf(outcomes[g.Key], g)).OrderBy(x => x.Code, StringComparer.OrdinalIgnoreCase).ToList());
            }).ToList();
            var all = subjects.Select(x => Sum(x.Marks.ToList())).ToList();
            var average = Percent((all.Sum(x => x.Obtained), all.Sum(x => x.Max)));
            var lessons = attendance?[s.StudentProfileId].GroupBy(a => a.Status).ToDictionary(g => g.Key, g => g.Sum(a => a.Count));
            var total = lessons?.Values.Sum() ?? 0;
            int Of(int status) => lessons!.GetValueOrDefault(status);
            var report = d.Reports.GetValueOrDefault(s.StudentProfileId);
            return new ReportContent(s.Name, s.RegistrationNumber, LevelName(s.InstitutionType, s.Level), s.Programme, campuses.FirstOrDefault(c => c.Id == s.CampusId)?.Name, school, r.Name, r.PeriodFrom, r.PeriodTo,
                r.Message, subjects, average, GradeFor(average, schoolRanges),
                total == 0 ? null : new ReportAttendance(total, Of(1), Of(3), Of(2), Of(4), days.GetValueOrDefault(s.StudentProfileId), Math.Round(100m * (Of(1) + Of(3)) / total, 1, MidpointRounding.AwayFromZero)),
                report?.GeneralComment, report?.GeneralByUserId is { } by ? writers.GetValueOrDefault(by) : null);
        });
    }

    private static ReportOutcome OutcomeOf(ReportOutcomeInfo o, IEnumerable<ReportOutcomeResult> evidence)
    {
        var max = o.Ratings.Count == 0 ? 0 : o.Ratings.Max(x => x.Points);
        var value = MasteryCalculator.Calculate(evidence.Select(e => (MasteryCalculator.ToScale(e.Percent, max), e.At)), (MasteryCalculationMethod)o.Method, o.Parameter, o.MasteryPoints);
        return new ReportOutcome(o.Code, o.Title, MasteryCalculator.Status(value, o.MasteryPoints, o.Ratings.Select(x => x.Points)), MasteryCalculator.RatingFor(value.Score, o.Ratings));
    }

    private static string ToJson(ReportContent c) => JsonSerializer.Serialize(c, Json);
    private static ReportContent? FromJson(string? json) => json is null ? null : JsonSerializer.Deserialize<ReportContent>(json, Json);

    // ── Publishing ───────────────────────────────────────────────────────────

    /// <summary>Every family gets its report. Comments of courses that were not handed in are left out; the marks are shown.</summary>
    public async Task<CommunityResult<ReportBoardDto>> PublishAsync(CommunityMember m, Guid id, PublishReportsRequest q, DateTime now, CancellationToken ct = default)
    {
        var (r, error) = await ManagedAsync<ReportBoardDto>(m, id, ct);
        if (error is not null) return error;
        var d = await LoadAsync(r!, ct);
        var waiting = d.Offerings.Count(o => d.In[o.Id].Any() && d.StatusOf(o.Id) != ReportCourseStatus.Approved);
        var general = ClassDtos(d, m).Where(c => c.TeacherUserId is not null).Sum(c => c.Students - c.Written);
        if (r!.Status == ReportRoundStatus.Writing && waiting + general > 0 && !q.AcceptMissing)
            return CommunityResult<ReportBoardDto>.Conflict($"Not everything is finished: {waiting} courses are not approved and {general} general comments are missing.");
        try { r.Publish(now); }
        catch (ArgumentException ex) { return CommunityResult<ReportBoardDto>.Conflict(ex.Plain()); }

        var contents = await ContentsAsync(d, d.Students, ct);
        var finished = d.Offerings.Where(o => d.StatusOf(o.Id) is ReportCourseStatus.HandedIn or ReportCourseStatus.Approved).Select(o => o.Id).ToHashSet();
        // A student without a course in the period has nothing to report on, unless somebody wrote a general comment.
        var given = d.Students.Where(s => contents[s.StudentProfileId] is { Subjects.Count: > 0 } or { GeneralComment: not null }).ToList();
        foreach (var s in given)
        {
            var c = contents[s.StudentProfileId];
            c = c with { Subjects = c.Subjects.Select(x => finished.Contains(x.OfferingId) ? x : x with { Comment = null, Effort = null, Behaviour = null }).ToList() };
            ReportOf(d, s.StudentProfileId).Publish(ToJson(c), now);
        }
        await store.SaveAsync(ct);
        if (q.Tell) await TellFamiliesAsync(r, given.Where(s => d.Reports[s.StudentProfileId].IsWithFamily).ToList(), "A report is ready", s => $"{r.Name}: the report of {s.Name} is ready to read.", ct);
        return CommunityResult<ReportBoardDto>.Success(await BoardAsync(r, m, ct));
    }

    private async Task TellFamiliesAsync(ReportRound r, IReadOnlyCollection<ReportPerson> students, string title, Func<ReportPerson, string> body, CancellationToken ct)
    {
        var parents = (await store.ParentsAsync(students.Select(s => s.StudentProfileId).ToList(), ct)).ToLookup(p => p.StudentProfileId, p => p.ParentUserId);
        foreach (var s in students) await TellAsync(parents[s.StudentProfileId].Append(s.UserId).Distinct().ToList(), title, body(s), ct);
    }

    public async Task<CommunityResult<ReportBoardDto>> HoldAsync(CommunityMember m, Guid id, Guid studentProfileId, HoldReportRequest q, CancellationToken ct = default)
    {
        var (r, error) = await ManagedAsync<ReportBoardDto>(m, id, ct);
        if (error is not null) return error;
        var d = await LoadAsync(r!, ct);
        if (d.Students.FirstOrDefault(s => s.StudentProfileId == studentProfileId) is not { } student) return CommunityResult<ReportBoardDto>.NotFound("Student not found.");
        var report = ReportOf(d, studentProfileId);
        var release = report.Held && !q.Held;
        try { report.Hold(q.Held, q.Reason); }
        catch (ArgumentException ex) { return CommunityResult<ReportBoardDto>.Invalid(ex.Plain()); }
        await store.SaveAsync(ct);
        if (release && report.IsWithFamily) await TellFamiliesAsync(r!, [student], "A report is ready", s => $"{r!.Name}: the report of {s.Name} is ready to read.", ct);
        return CommunityResult<ReportBoardDto>.Success(await BoardAsync(r!, m, ct));
    }

    /// <summary>
    /// The school changes the words of one report. Before publishing this is proofreading; after it the family gets the corrected report,
    /// with the marks and attendance as they are now. Subjects that are not sent keep the words they have.
    /// </summary>
    public async Task<CommunityResult<StudentReportDto>> CorrectAsync(CommunityMember m, Guid id, Guid studentProfileId, CorrectReportRequest q, DateTime now, CancellationToken ct = default)
    {
        var (r, error) = await ManagedAsync<StudentReportDto>(m, id, ct);
        if (error is not null) return error;
        if (r!.Status == ReportRoundStatus.Draft) return CommunityResult<StudentReportDto>.Conflict("Open the writing first.");
        var d = await LoadAsync(r, ct);
        if (d.Students.FirstOrDefault(s => s.StudentProfileId == studentProfileId) is not { } student) return CommunityResult<StudentReportDto>.NotFound("Student not found.");
        var mine = d.Offerings.Where(o => d.In[o.Id].Contains(studentProfileId)).Select(o => o.Id).ToHashSet();
        try
        {
            foreach (var s in q.Subjects ?? [])
            {
                if (!mine.Contains(s.OfferingId)) return CommunityResult<StudentReportDto>.Invalid("The student is not in one of the courses.");
                if (!TryRating(s.Effort, out var effort) || !TryRating(s.Behaviour, out var behaviour)) return CommunityResult<StudentReportDto>.Invalid("Choose a rating from the list.");
                Write(d, s.OfferingId, studentProfileId, s.Comment, effort, behaviour, m.UserId);
            }
            // The class teacher's comment stays theirs when the school changes a word of it.
            WriteGeneral(d, studentProfileId, q.GeneralComment, d.Reports.GetValueOrDefault(studentProfileId)?.GeneralByUserId ?? m.UserId);
        }
        catch (ArgumentException ex) { return CommunityResult<StudentReportDto>.Invalid(ex.Plain()); }

        var report = ReportOf(d, studentProfileId);
        if (r.Status == ReportRoundStatus.Published)
        {
            var sent = (q.Subjects ?? []).Select(s => s.OfferingId).ToHashSet();
            var before = FromJson(report.ContentJson)?.Subjects.ToDictionary(s => s.OfferingId) ?? [];
            var c = (await ContentsAsync(d, [student], ct))[studentProfileId];
            c = c with
            {
                Subjects = c.Subjects.Select(s => sent.Contains(s.OfferingId) ? s
                    : before.GetValueOrDefault(s.OfferingId) is { } b ? s with { Comment = b.Comment, Effort = b.Effort, Behaviour = b.Behaviour } : s with { Comment = null, Effort = null, Behaviour = null }).ToList()
            };
            report.Publish(ToJson(c), now);
        }
        await store.SaveAsync(ct);
        if (r.Status == ReportRoundStatus.Published && q.Tell && report.IsWithFamily)
            await TellFamiliesAsync(r, [student], report.CorrectedAt is null ? "A report is ready" : "A report was corrected",
                s => report.CorrectedAt is null ? $"{r.Name}: the report of {s.Name} is ready to read." : $"{r.Name}: the school corrected the report of {s.Name}.", ct);
        return CommunityResult<StudentReportDto>.Success(await DtoAsync(m, d, student, ct));
    }

    private async Task<StudentReportDto> DtoAsync(CommunityMember m, RoundData d, ReportPerson s, CancellationToken ct)
    {
        var x = d.Reports.GetValueOrDefault(s.StudentProfileId);
        var kept = FromJson(x?.ContentJson);
        return new StudentReportDto(d.Round.Id, s.StudentProfileId, kept is not null, Manages(d.Round, m) && d.Round.Status != ReportRoundStatus.Draft, x?.Held == true, x?.HeldReason, x?.PublishedAt, x?.CorrectedAt, x?.SeenAt,
            kept ?? (await ContentsAsync(d, [s], ct))[s.StudentProfileId]);
    }

    // ── Reading ──────────────────────────────────────────────────────────────

    /// <summary>The student themself, or a parent's children.</summary>
    private async Task<IReadOnlyDictionary<Guid, string>> OwnStudentsAsync(CommunityMember m, CancellationToken ct)
    {
        if (m.IsParent) return m.Children.DistinctBy(c => c.StudentProfileId).ToDictionary(c => c.StudentProfileId, c => c.Name);
        return m.IsStudent && await store.StudentOfUserAsync(m.UserId, ct) is { } own ? new Dictionary<Guid, string> { [own] = m.Name } : new Dictionary<Guid, string>();
    }

    /// <param name="studentProfileId">Only this child.</param>
    public async Task<CommunityResult<IReadOnlyList<MyReportDto>>> MineAsync(CommunityMember m, Guid? studentProfileId, CancellationToken ct = default)
    {
        var own = await OwnStudentsAsync(m, ct);
        if (studentProfileId is { } one && !own.ContainsKey(one)) return CommunityResult<IReadOnlyList<MyReportDto>>.NotFound("Student not found.");
        var reports = await store.FamilyReportsAsync(studentProfileId is { } only ? [only] : own.Keys.ToList(), ct);
        return CommunityResult<IReadOnlyList<MyReportDto>>.Success(reports.Where(x => x.IsWithFamily && x.ContentJson is not null).Select(x =>
        {
            var c = FromJson(x.ContentJson)!;
            return new MyReportDto(x.RoundId, x.StudentProfileId, own[x.StudentProfileId], c.Round, c.ClassName, x.PublishedAt!.Value, x.CorrectedAt, c.Average, c.Grade, x.SeenAt is null);
        }).ToList());
    }

    /// <summary>One report: for the family once it is published; for the admins at any time; for the class teacher too.</summary>
    public async Task<CommunityResult<StudentReportDto>> StudentAsync(CommunityMember m, Guid id, Guid studentProfileId, DateTime now, CancellationToken ct = default)
    {
        var missing = CommunityResult<StudentReportDto>.NotFound("Report not found.");
        var r = await store.RoundAsync(id, ct);
        if (r is null || !InSchool(r.TenantId, m)) return missing;
        if (m.IsStudent || m.IsParent)
        {
            if (!(await OwnStudentsAsync(m, ct)).ContainsKey(studentProfileId) || (await store.StudentReportsAsync(id, [studentProfileId], ct)).FirstOrDefault() is not { IsWithFamily: true, ContentJson: not null } x) return missing;
            // The school asks whether the parents have read it; a student counts where nobody is linked.
            if (x.SeenAt is null && (m.IsParent || (await store.ParentsAsync([studentProfileId], ct)).Count == 0)) { x.Seen(now); await store.SaveAsync(ct); }
            return CommunityResult<StudentReportDto>.Success(new StudentReportDto(id, studentProfileId, true, false, false, null, x.PublishedAt, x.CorrectedAt, x.SeenAt, FromJson(x.ContentJson)!));
        }
        if (!Manages(r, m) && !(m.IsFaculty && r.Status != ReportRoundStatus.Draft)) return missing;
        var d = await LoadAsync(r, ct);
        if (d.Students.FirstOrDefault(s => s.StudentProfileId == studentProfileId) is not { } student || !(Manages(r, m) || d.ClassTeacher(student.DepartmentId, student.Level) == m.UserId)) return missing;
        return CommunityResult<StudentReportDto>.Success(await DtoAsync(m, d, student, ct));
    }

    /// <summary>The reports of a class (or the whole round) to print, for the admins and the class teacher.</summary>
    public async Task<CommunityResult<IReadOnlyList<StudentReportDto>>> PrintAsync(CommunityMember m, Guid id, Guid? departmentId, int? level, CancellationToken ct = default)
    {
        var r = await store.RoundAsync(id, ct);
        if (r is null || !(Manages(r, m) || (m.IsFaculty && InSchool(r.TenantId, m) && r.Status != ReportRoundStatus.Draft))) return CommunityResult<IReadOnlyList<StudentReportDto>>.NotFound("Reports not found.");
        var d = await LoadAsync(r, ct);
        var students = d.Students.Where(s => (departmentId is null || s.DepartmentId == departmentId) && (level is null || s.Level == level) && d.Reports.GetValueOrDefault(s.StudentProfileId)?.Held != true
            && (Manages(r, m) || d.ClassTeacher(s.DepartmentId, s.Level) == m.UserId)).OrderBy(s => s.Level).ThenBy(s => s.Department).ThenBy(s => s.Name, StringComparer.CurrentCulture).ToList();
        if (students.Count == 0) return CommunityResult<IReadOnlyList<StudentReportDto>>.NotFound("There are no reports to print.");
        if (students.Count > 300) return CommunityResult<IReadOnlyList<StudentReportDto>>.Invalid("Print one class at a time.");
        var live = await ContentsAsync(d, students.Where(s => d.Reports.GetValueOrDefault(s.StudentProfileId)?.ContentJson is null).ToList(), ct);
        return CommunityResult<IReadOnlyList<StudentReportDto>>.Success(students.Select(s =>
        {
            var x = d.Reports.GetValueOrDefault(s.StudentProfileId);
            var kept = FromJson(x?.ContentJson);
            return new StudentReportDto(id, s.StudentProfileId, kept is not null, false, false, null, x?.PublishedAt, x?.CorrectedAt, x?.SeenAt, kept ?? live[s.StudentProfileId]);
        }).ToList());
    }
}
