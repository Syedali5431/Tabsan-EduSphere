using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Application.Lms;
using Tabsan.EduSphere.Domain.Lms;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.Infrastructure.Lms;

/// <summary>Plan M19.13: students' notes in the database (see <see cref="NotebookService"/>).</summary>
public sealed class NotebookStore(ApplicationDbContext db) : INotebookStore
{
    public Task<List<StudentNote>> NotesAsync(Guid userId, CancellationToken ct = default)
        => db.StudentNotes.AsNoTracking().Where(n => n.UserId == userId).OrderByDescending(n => n.IsPinned).ThenByDescending(n => n.UpdatedAt ?? n.CreatedAt).ToListAsync(ct);

    public Task<StudentNote?> NoteAsync(Guid id, CancellationToken ct = default) => db.StudentNotes.FirstOrDefaultAsync(n => n.Id == id, ct);

    public async Task<IReadOnlyList<(Guid Id, string Name)>> CoursesAsync(Guid userId, CancellationToken ct = default)
    {
        var rows = await (from e in db.Enrollments.AsNoTracking()
                          join p in db.StudentProfiles.AsNoTracking() on e.StudentProfileId equals p.Id
                          join o in db.CourseOfferings.AsNoTracking() on e.CourseOfferingId equals o.Id
                          where p.UserId == userId
                          select new { o.Id, o.Course.Code, o.Course.Title, o.Semester.StartDate }).Distinct().ToListAsync(ct);
        return rows.DistinctBy(r => r.Id).OrderByDescending(r => r.StartDate).ThenBy(r => r.Title, StringComparer.CurrentCulture).Select(r => (r.Id, $"{r.Code} — {r.Title}")).ToList();
    }

    public void Add(StudentNote note) => db.StudentNotes.Add(note);
    public void Remove(StudentNote note) => db.StudentNotes.Remove(note);
    public Task SaveAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
