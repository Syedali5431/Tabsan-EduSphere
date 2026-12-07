using Microsoft.EntityFrameworkCore;
using Tabsan.EduSphere.Application.Lms.Activities;
using Tabsan.EduSphere.Domain.Lms;
using Tabsan.EduSphere.Infrastructure.Persistence;

namespace Tabsan.EduSphere.Infrastructure.Lms;

/// <summary>Videos' captions and questions in the database (see <see cref="VideoExtrasService"/>).</summary>
public sealed class VideoExtrasStore(ApplicationDbContext db) : IVideoExtrasStore
{
    public async Task<(string Title, Guid OfferingId)?> VideoAsync(Guid videoId, CancellationToken ct = default)
    {
        var row = await (from v in db.ContentVideos.AsNoTracking()
                         join m in db.CourseContentModules.AsNoTracking() on v.ModuleId equals m.Id
                         where v.Id == videoId
                         select new { v.Title, m.OfferingId }).FirstOrDefaultAsync(ct);
        return row is null ? null : (row.Title, row.OfferingId);
    }

    public Task<List<VideoCaption>> CaptionsAsync(Guid videoId, CancellationToken ct = default) => db.VideoCaptions.Where(c => c.VideoId == videoId).ToListAsync(ct);
    public Task<VideoCaption?> CaptionAsync(Guid captionId, CancellationToken ct = default) => db.VideoCaptions.FirstOrDefaultAsync(c => c.Id == captionId, ct);
    public Task<List<VideoQuestion>> QuestionsAsync(Guid videoId, CancellationToken ct = default) => db.VideoQuestions.Where(q => q.VideoId == videoId).ToListAsync(ct);
    public Task<VideoQuestion?> QuestionAsync(Guid questionId, CancellationToken ct = default) => db.VideoQuestions.FirstOrDefaultAsync(q => q.Id == questionId, ct);

    public Task<List<VideoQuestionAnswer>> AnswersAsync(IReadOnlyCollection<Guid> questionIds, CancellationToken ct = default)
    {
        var ids = questionIds.ToList();
        return ids.Count == 0 ? Task.FromResult(new List<VideoQuestionAnswer>()) : db.VideoQuestionAnswers.Where(a => ids.Contains(a.QuestionId)).ToListAsync(ct);
    }

    public void Add(object entity) => db.Add(entity);
    public void Remove(object entity) => db.Remove(entity);
    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
