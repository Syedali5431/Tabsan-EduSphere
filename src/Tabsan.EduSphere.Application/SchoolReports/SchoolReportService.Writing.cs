using Tabsan.EduSphere.Application.Community;
using Tabsan.EduSphere.Domain.SchoolReports;

namespace Tabsan.EduSphere.Application.SchoolReports;

// What teachers write, and the school's answer to it.
public sealed partial class SchoolReportService
{
    private static bool TryRating(string? text, out ReportRating? rating)
    {
        rating = null;
        if (string.IsNullOrWhiteSpace(text)) return true;
        if (!Enum.TryParse<ReportRating>(text, true, out var r) || !Enum.IsDefined(r)) return false;
        rating = r;
        return true;
    }

    /// <summary>The course in the round, for its teacher and the admins.</summary>
    private async Task<(RoundData? Data, ReportOffering? Offering, CommunityResult<SubjectReportsDto>? Error)> CourseAsync(CommunityMember m, Guid id, Guid offeringId, CancellationToken ct)
    {
        var missing = CommunityResult<SubjectReportsDto>.NotFound("Course not found.");
        var r = await store.RoundAsync(id, ct);
        if (r is null || !InSchool(r.TenantId, m) || !(Manages(r, m) || (m.IsFaculty && r.Status != ReportRoundStatus.Draft))) return (null, null, missing);
        var d = await LoadAsync(r, ct);
        var o = d.Offerings.FirstOrDefault(x => x.Id == offeringId);
        return o is null || !d.In[o.Id].Any() || !(Manages(r, m) || o.TeacherUserId == m.UserId) ? (null, null, missing) : (d, o, null);
    }

    public async Task<CommunityResult<SubjectReportsDto>> CourseReportsAsync(CommunityMember m, Guid id, Guid offeringId, CancellationToken ct = default)
    {
        var (d, o, error) = await CourseAsync(m, id, offeringId, ct);
        return error ?? CommunityResult<SubjectReportsDto>.Success(await CourseReportsAsync(m, d!, o!, ct));
    }

    private async Task<SubjectReportsDto> CourseReportsAsync(CommunityMember m, RoundData d, ReportOffering o, CancellationToken ct)
    {
        var r = d.Round;
        var inside = d.In[o.Id].ToHashSet();
        var ids = inside.ToList();
        var contents = await ContentsAsync(d, d.Students.Where(s => inside.Contains(s.StudentProfileId)).ToList(), ct);
        var attendance = (await store.AttendanceAsync(ids, r.PeriodFrom, r.PeriodTo, ct)).Where(a => a.OfferingId == o.Id).ToLookup(a => a.StudentProfileId);
        var before = await store.CommentsBeforeAsync(r.Id, o.CourseId, ids, ct);
        var rows = d.Students.Where(s => inside.Contains(s.StudentProfileId)).Select(s =>
        {
            var subject = contents[s.StudentProfileId].Subjects.First(x => x.OfferingId == o.Id);
            var lessons = attendance[s.StudentProfileId].ToList();
            var written = d.Subjects.GetValueOrDefault((o.Id, s.StudentProfileId));
            return new SubjectReportRowDto(s.StudentProfileId, s.Name, s.RegistrationNumber, subject.Marks, subject.Percent, subject.Grade,
                lessons.Count == 0 ? null : Math.Round(100m * lessons.Where(a => a.Status is 1 or 3).Sum(a => a.Count) / lessons.Sum(a => a.Count), 1), written?.Comment, written?.Effort?.ToString(), written?.Behaviour?.ToString(),
                before.GetValueOrDefault(s.StudentProfileId));
        }).ToList();
        var campuses = await store.CampusesAsync(r.TenantId, ct);
        return new SubjectReportsDto(r.Id, r.Name, r.Status.ToString(), r.DueAt, r.AsksRatings, CourseDto(d, o, m, campuses), CanWrite(d, o, m),
            Manages(r, m) && r.Status == ReportRoundStatus.Writing && d.StatusOf(o.Id) is ReportCourseStatus.HandedIn or ReportCourseStatus.Approved, rows, await PhrasesAsync(m, ct));
    }

    private static bool CanWrite(RoundData d, ReportOffering o, CommunityMember m)
        => d.Round.Status == ReportRoundStatus.Writing && (Manages(d.Round, m) || (o.TeacherUserId == m.UserId && d.Courses.GetValueOrDefault(o.Id) is null or { TeacherWrites: true }));

    /// <summary>Keeps what is written so far; handing in gives the course to the school once every student has their comment.</summary>
    public async Task<CommunityResult<SubjectReportsDto>> WriteAsync(CommunityMember m, Guid id, Guid offeringId, WriteSubjectReportsRequest q, DateTime now, CancellationToken ct = default)
    {
        var (d, o, error) = await CourseAsync(m, id, offeringId, ct);
        if (error is not null) return error;
        if (!CanWrite(d!, o!, m)) return CommunityResult<SubjectReportsDto>.Conflict(d!.Round.Status == ReportRoundStatus.Writing ? "You handed this course in. The school can send it back to you." : "Nobody is writing these reports now.");
        var inside = d!.In[o!.Id].ToHashSet();
        try
        {
            foreach (var w in q.Students ?? [])
            {
                if (!inside.Contains(w.StudentProfileId)) return CommunityResult<SubjectReportsDto>.Invalid("One of the students is not in this course.");
                if (!TryRating(w.Effort, out var effort) || !TryRating(w.Behaviour, out var behaviour)) return CommunityResult<SubjectReportsDto>.Invalid("Choose a rating from the list.");
                Write(d, o.Id, w.StudentProfileId, w.Comment, effort, behaviour, m.UserId);
            }
        }
        catch (ArgumentException ex) { return CommunityResult<SubjectReportsDto>.Invalid(ex.Message); }

        var course = d.Courses.GetValueOrDefault(o.Id);
        if (course is null) { store.Add(course = new ReportCourse(id, o.Id)); d.Courses[o.Id] = course; }
        var missing = inside.Count - d.Written(o.Id);
        // What was written is kept even when it cannot be handed in yet.
        if (q.HandIn && missing == 0) course.HandIn(now);
        await store.SaveAsync(ct);
        if (q.HandIn && missing > 0)
            return CommunityResult<SubjectReportsDto>.Conflict(missing == 1 ? "Saved, but not handed in: one student is not finished." : $"Saved, but not handed in: {missing} students are not finished.");
        if (q.HandIn && d.Offerings.Where(x => d.In[x.Id].Any()).All(x => d.StatusOf(x.Id) is ReportCourseStatus.HandedIn or ReportCourseStatus.Approved) && d.Round.CreatedByUserId != m.UserId)
            await TellAsync([d.Round.CreatedByUserId], "All courses are handed in", $"{d.Round.Name}: every course has its comments. They can be approved and published.", ct);
        return CommunityResult<SubjectReportsDto>.Success(await CourseReportsAsync(m, d, o, ct));
    }

    private void Write(RoundData d, Guid offering, Guid student, string? comment, ReportRating? effort, ReportRating? behaviour, Guid by)
    {
        var s = d.Subjects.GetValueOrDefault((offering, student));
        var isNew = s is null;
        s ??= new SubjectReport(d.Round.Id, offering, student);
        if (!s.Write(comment, effort, behaviour, by) || !isNew) return;
        store.Add(s);
        d.Subjects[(offering, student)] = s;
    }

    public async Task<CommunityResult<SubjectReportsDto>> DecideAsync(CommunityMember m, Guid id, Guid offeringId, DecideReportCourseRequest q, CancellationToken ct = default)
    {
        var (d, o, error) = await CourseAsync(m, id, offeringId, ct);
        if (error is not null) return error;
        if (!Manages(d!.Round, m)) return CommunityResult<SubjectReportsDto>.Forbidden("Only admins approve reports.");
        if (d.Round.Status != ReportRoundStatus.Writing || d.Courses.GetValueOrDefault(o!.Id) is not { Status: ReportCourseStatus.HandedIn or ReportCourseStatus.Approved } course)
            return CommunityResult<SubjectReportsDto>.Conflict("The course is not handed in.");
        try
        {
            if (q.Approve) course.Approve(m.UserId);
            else course.SendBack(q.Note, m.UserId);
        }
        catch (ArgumentException ex) { return CommunityResult<SubjectReportsDto>.Invalid(ex.Message); }
        await store.SaveAsync(ct);
        if (!q.Approve && o!.TeacherUserId is { } teacher && teacher != m.UserId) await TellAsync([teacher], "Reports sent back to you", $"{d.Round.Name}, {o.Title}: {course.Note}", ct);
        return CommunityResult<SubjectReportsDto>.Success(await CourseReportsAsync(m, d, o!, ct));
    }

    public async Task<CommunityResult<ReportBoardDto>> ApproveAllAsync(CommunityMember m, Guid id, CancellationToken ct = default)
    {
        var (r, error) = await ManagedAsync<ReportBoardDto>(m, id, ct);
        if (error is not null) return error;
        if (r!.Status != ReportRoundStatus.Writing) return CommunityResult<ReportBoardDto>.Conflict("Nobody is writing these reports now.");
        foreach (var c in (await store.CoursesAsync([id], ct)).Where(c => c.Status == ReportCourseStatus.HandedIn)) c.Approve(m.UserId);
        await store.SaveAsync(ct);
        return CommunityResult<ReportBoardDto>.Success(await BoardAsync(r, m, ct));
    }

    // ── General comments ─────────────────────────────────────────────────────

    private async Task<(RoundData? Data, ReportClassDto? Class, List<ReportPerson> Students, CommunityResult<GeneralCommentsDto>? Error)> ClassAsync(CommunityMember m, Guid id, Guid departmentId, int level,
        CancellationToken ct)
    {
        var missing = CommunityResult<GeneralCommentsDto>.NotFound("Class not found.");
        var r = await store.RoundAsync(id, ct);
        if (r is null || !InSchool(r.TenantId, m) || !(Manages(r, m) || (m.IsFaculty && r.Status != ReportRoundStatus.Draft))) return (null, null, [], missing);
        var d = await LoadAsync(r, ct);
        var c = ClassDtos(d, m).FirstOrDefault(x => x.DepartmentId == departmentId && x.Level == level);
        return c is null || !(Manages(r, m) || c.Mine) ? (null, null, [], missing) : (d, c, d.Students.Where(s => s.DepartmentId == departmentId && s.Level == level).ToList(), null);
    }

    /// <summary>A class with each student's report so far, for the general comments.</summary>
    public async Task<CommunityResult<GeneralCommentsDto>> ClassReportsAsync(CommunityMember m, Guid id, Guid departmentId, int level, CancellationToken ct = default)
    {
        var (d, c, students, error) = await ClassAsync(m, id, departmentId, level, ct);
        return error ?? CommunityResult<GeneralCommentsDto>.Success(await ClassReportsAsync(m, d!, c!, students, ct));
    }

    private async Task<GeneralCommentsDto> ClassReportsAsync(CommunityMember m, RoundData d, ReportClassDto c, List<ReportPerson> students, CancellationToken ct)
    {
        var contents = await ContentsAsync(d, students, ct);
        return new GeneralCommentsDto(d.Round.Id, d.Round.Name, d.Round.Status.ToString(), d.Round.DueAt, c, d.Round.Status == ReportRoundStatus.Writing,
            students.Select(s => new GeneralCommentRowDto(s.StudentProfileId, s.Name, s.RegistrationNumber, contents[s.StudentProfileId])).ToList(), await PhrasesAsync(m, ct));
    }

    public async Task<CommunityResult<GeneralCommentsDto>> WriteGeneralAsync(CommunityMember m, Guid id, WriteGeneralCommentsRequest q, CancellationToken ct = default)
    {
        var (d, c, students, error) = await ClassAsync(m, id, q.DepartmentId, q.Level, ct);
        if (error is not null) return error;
        if (d!.Round.Status != ReportRoundStatus.Writing) return CommunityResult<GeneralCommentsDto>.Conflict("Nobody is writing these reports now.");
        var inside = students.Select(s => s.StudentProfileId).ToHashSet();
        try
        {
            foreach (var w in q.Students ?? [])
            {
                if (!inside.Contains(w.StudentProfileId)) return CommunityResult<GeneralCommentsDto>.Invalid("One of the students is not in this class.");
                WriteGeneral(d, w.StudentProfileId, w.Comment, m.UserId);
            }
        }
        catch (ArgumentException ex) { return CommunityResult<GeneralCommentsDto>.Invalid(ex.Message); }
        await store.SaveAsync(ct);
        return CommunityResult<GeneralCommentsDto>.Success(await ClassReportsAsync(m, d, ClassDtos(d, m).First(x => x.DepartmentId == c!.DepartmentId && x.Level == c.Level), students, ct));
    }

    private StudentReport ReportOf(RoundData d, Guid student)
    {
        if (d.Reports.GetValueOrDefault(student) is { } x) return x;
        store.Add(x = new StudentReport(d.Round.Id, student));
        return d.Reports[student] = x;
    }

    private void WriteGeneral(RoundData d, Guid student, string? comment, Guid by)
    {
        if (string.IsNullOrWhiteSpace(comment) && !d.Reports.ContainsKey(student)) return;
        ReportOf(d, student).Write(comment, by);
    }

    // ── Sentences to use again ───────────────────────────────────────────────

    private async Task<IReadOnlyList<ReportPhraseDto>> PhrasesAsync(CommunityMember m, CancellationToken ct)
        => (await store.PhrasesAsync(m.UserId, ct)).Select(p => new ReportPhraseDto(p.Id, p.Text)).ToList();

    public async Task<CommunityResult<IReadOnlyList<ReportPhraseDto>>> MyPhrasesAsync(CommunityMember m, CancellationToken ct = default)
        => m.IsManager || m.IsFaculty ? CommunityResult<IReadOnlyList<ReportPhraseDto>>.Success(await PhrasesAsync(m, ct)) : CommunityResult<IReadOnlyList<ReportPhraseDto>>.Forbidden("Teachers and admins write the reports.");

    public async Task<CommunityResult<IReadOnlyList<ReportPhraseDto>>> AddPhraseAsync(CommunityMember m, SaveReportPhraseRequest q, CancellationToken ct = default)
    {
        if (!m.IsManager && !m.IsFaculty) return CommunityResult<IReadOnlyList<ReportPhraseDto>>.Forbidden("Teachers and admins write the reports.");
        var mine = await store.PhrasesAsync(m.UserId, ct);
        if (mine.Count >= ReportPhrase.MaxEach) return CommunityResult<IReadOnlyList<ReportPhraseDto>>.Conflict($"You can keep up to {ReportPhrase.MaxEach} sentences.");
        try
        {
            var phrase = new ReportPhrase(m.UserId, q.Text);
            if (mine.All(p => p.Text != phrase.Text)) store.Add(phrase);
        }
        catch (ArgumentException ex) { return CommunityResult<IReadOnlyList<ReportPhraseDto>>.Invalid(ex.Message); }
        await store.SaveAsync(ct);
        return CommunityResult<IReadOnlyList<ReportPhraseDto>>.Success(await PhrasesAsync(m, ct));
    }

    public async Task<CommunityResult<IReadOnlyList<ReportPhraseDto>>> RemovePhraseAsync(CommunityMember m, Guid id, CancellationToken ct = default)
    {
        if ((await store.PhrasesAsync(m.UserId, ct)).FirstOrDefault(p => p.Id == id) is not { } phrase) return CommunityResult<IReadOnlyList<ReportPhraseDto>>.NotFound("Sentence not found.");
        store.Remove(phrase);
        await store.SaveAsync(ct);
        return CommunityResult<IReadOnlyList<ReportPhraseDto>>.Success(await PhrasesAsync(m, ct));
    }
}
