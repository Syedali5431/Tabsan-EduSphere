using System.Text;
using Tabsan.EduSphere.Domain.Lms;

namespace Tabsan.EduSphere.Application.Lms;

/// <param name="PagePath">The portal page it is written on (/Portal/…); kept from when the note was made.</param>
/// <param name="LastSeen">When changing a note: its <see cref="NoteDto.UpdatedAt"/> as the person saw it, so a change made on another device is not lost.</param>
public sealed record SaveNoteRequest(Guid? CourseOfferingId, string? Title, string? Body, string? PageTitle, string? PagePath, bool IsPinned, DateTime? LastSeen = null);

public sealed record NoteDto(Guid Id, Guid? CourseOfferingId, string? Course, string Title, string Body, string? PageTitle, string? PagePath, bool IsPinned, DateTime UpdatedAt);
public sealed record NotebookCourseDto(Guid Id, string Name, int Notes);
/// <param name="Courses">The courses the student is or was in, with how many notes each has.</param>
public sealed record NotebookDto(IReadOnlyList<NoteDto> Notes, IReadOnlyList<NotebookCourseDto> Courses, int Total);

public sealed record NoteResult<T>(T? Value, int Status, string? Error)
{
    public bool Ok => Status is 200 or 201;
    public static NoteResult<T> Success(T value, int status = 200) => new(value, status, null);
    public static NoteResult<T> Fail(int status, string error) => new(default, status, error);
}

public interface INotebookStore
{
    /// <summary>The person's notes, pinned ones first, then the latest.</summary>
    Task<List<StudentNote>> NotesAsync(Guid userId, CancellationToken ct = default);
    Task<StudentNote?> NoteAsync(Guid id, CancellationToken ct = default);
    /// <summary>The courses a student is or was enrolled in.</summary>
    Task<IReadOnlyList<(Guid Id, string Name)>> CoursesAsync(Guid userId, CancellationToken ct = default);
    void Add(StudentNote note);
    void Remove(StudentNote note);
    Task SaveAsync(CancellationToken ct = default);
}

/// <summary>Plan M19.13 — a student's notebook: private notes about a course, the page they were written on, or anything. Only the student reads them.</summary>
public sealed class NotebookService(INotebookStore store)
{
    public const int MaxNotes = 2000;

    public async Task<NotebookDto> ListAsync(Guid userId, Guid? offeringId, string? pagePath, string? search, CancellationToken ct = default)
    {
        var all = await store.NotesAsync(userId, ct);
        var courses = await store.CoursesAsync(userId, ct);
        var names = courses.ToDictionary(c => c.Id, c => c.Name);
        IEnumerable<StudentNote> shown = all;
        if (offeringId is { } o) shown = shown.Where(n => n.CourseOfferingId == o);
        if (!string.IsNullOrWhiteSpace(pagePath)) shown = shown.Where(n => string.Equals(n.PagePath, pagePath.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var words = search.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            shown = shown.Where(n => words.All(w => n.Title.Contains(w, StringComparison.CurrentCultureIgnoreCase) || n.Body.Contains(w, StringComparison.CurrentCultureIgnoreCase)
                                                    || (n.PageTitle?.Contains(w, StringComparison.CurrentCultureIgnoreCase) ?? false)));
        }
        return new NotebookDto(shown.Select(n => Dto(n, names)).ToList(), courses.Select(c => new NotebookCourseDto(c.Id, c.Name, all.Count(n => n.CourseOfferingId == c.Id))).ToList(), all.Count);
    }

    private static NoteDto Dto(StudentNote n, IReadOnlyDictionary<Guid, string> names)
        => new(n.Id, n.CourseOfferingId, n.CourseOfferingId is { } o ? names.GetValueOrDefault(o) : null, n.Title, n.Body, n.PageTitle, n.PagePath, n.IsPinned, n.UpdatedAt ?? n.CreatedAt);

    public async Task<NoteResult<NoteDto>> SaveAsync(Guid userId, Guid? id, SaveNoteRequest r, CancellationToken ct = default)
    {
        var names = (await store.CoursesAsync(userId, ct)).ToDictionary(c => c.Id, c => c.Name);
        StudentNote note;
        try
        {
            if (id is { } own)
            {
                if (await store.NoteAsync(own, ct) is not { } found || found.UserId != userId) return NoteResult<NoteDto>.Fail(404, "Note not found.");
                if (r.LastSeen is { } seen && Math.Abs(((found.UpdatedAt ?? found.CreatedAt) - seen).TotalSeconds) >= 1)
                    return NoteResult<NoteDto>.Fail(409, "This note was changed on another device. Copy your text, open the note again and add it.");
                if (r.CourseOfferingId is { } c && c != found.CourseOfferingId && !names.ContainsKey(c)) return NoteResult<NoteDto>.Fail(400, "Choose one of your courses.");
                note = found;
                note.Edit(r.CourseOfferingId, r.Title, r.Body, r.IsPinned);
            }
            else
            {
                if (r.CourseOfferingId is { } c && !names.ContainsKey(c)) return NoteResult<NoteDto>.Fail(400, "Choose one of your courses.");
                if ((await store.NotesAsync(userId, ct)).Count >= MaxNotes) return NoteResult<NoteDto>.Fail(400, $"You can keep up to {MaxNotes} notes. Delete some first.");
                note = new StudentNote(userId, r.CourseOfferingId, r.Title, r.Body, r.PageTitle, r.PagePath, r.IsPinned);
                store.Add(note);
            }
        }
        catch (ArgumentException ex) { return NoteResult<NoteDto>.Fail(400, ex.Message); }
        await store.SaveAsync(ct);
        return NoteResult<NoteDto>.Success(Dto(note, names), id is null ? 201 : 200);
    }

    public async Task<NoteResult<bool>> DeleteAsync(Guid userId, Guid id, CancellationToken ct = default)
    {
        if (await store.NoteAsync(id, ct) is not { } note || note.UserId != userId) return NoteResult<bool>.Fail(404, "Note not found.");
        store.Remove(note);
        await store.SaveAsync(ct);
        return NoteResult<bool>.Success(true);
    }

    /// <summary>All notes (or one course's) as a text file, by course.</summary>
    public async Task<string> ExportAsync(Guid userId, Guid? offeringId, CancellationToken ct = default)
    {
        var notes = (await ListAsync(userId, offeringId, null, null, ct)).Notes;
        var sb = new StringBuilder();
        foreach (var g in notes.GroupBy(n => n.Course ?? "").OrderBy(g => g.Key.Length == 0 ? 1 : 0).ThenBy(g => g.Key, StringComparer.CurrentCulture))
        {
            if (g.Key.Length > 0) sb.Append("# ").Append(g.Key).Append("\r\n\r\n");
            foreach (var n in g.OrderBy(n => n.UpdatedAt))
            {
                sb.Append("## ").Append(n.Title).Append("\r\n").Append(n.UpdatedAt.ToString("yyyy-MM-dd")).Append(n.PageTitle is null ? "" : " · " + n.PageTitle).Append("\r\n\r\n");
                sb.Append(n.Body.ReplaceLineEndings("\r\n")).Append("\r\n\r\n");
            }
        }
        return sb.ToString();
    }
}
