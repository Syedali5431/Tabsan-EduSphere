using Tabsan.EduSphere.Domain.Lms;

namespace Tabsan.EduSphere.Application.Lms.Activities;

public sealed record VideoCaptionDto(Guid Id, string Language, string Label, bool IsDefault);

public sealed record VideoChoiceDto(int Index, string Text, bool? Correct);

public sealed record VideoQuestionDto(Guid Id, int AtSeconds, string Question, IReadOnlyList<VideoChoiceDto> Choices, string? Explanation, int? MyChoice,
    bool? MyAnswerCorrect, int Answered, int AnsweredCorrectly);

/// <summary>A video's captions and questions (answers shown to the course's staff, or to a student once they answered).</summary>
public sealed record VideoExtrasDto(Guid VideoId, string Title, bool CanManage, IReadOnlyList<VideoCaptionDto> Captions, IReadOnlyList<VideoQuestionDto> Questions);

public sealed record SaveVideoQuestionRequest(int AtSeconds, string? Question, IReadOnlyList<VideoChoiceRequest>? Choices, string? Explanation);

public sealed record VideoChoiceRequest(string? Text, bool Correct);

public sealed record VideoAnswerRequest(int Choice);

public sealed record VideoAnswerDto(bool Correct, int CorrectChoice, string? Explanation);

/// <summary>Reads and keeps videos' captions and questions.</summary>
public interface IVideoExtrasStore
{
    /// <summary>The video's title and course (through its module), or null.</summary>
    Task<(string Title, Guid OfferingId)?> VideoAsync(Guid videoId, CancellationToken ct = default);
    Task<List<VideoCaption>> CaptionsAsync(Guid videoId, CancellationToken ct = default);
    Task<VideoCaption?> CaptionAsync(Guid captionId, CancellationToken ct = default);
    Task<List<VideoQuestion>> QuestionsAsync(Guid videoId, CancellationToken ct = default);
    Task<VideoQuestion?> QuestionAsync(Guid questionId, CancellationToken ct = default);
    Task<List<VideoQuestionAnswer>> AnswersAsync(IReadOnlyCollection<Guid> questionIds, CancellationToken ct = default);
    void Add(object entity);
    void Remove(object entity);
    Task SaveChangesAsync(CancellationToken ct = default);
}

/// <summary>
/// Captions and questions for a course's videos. Teachers add caption tracks (.vtt, or .srt turned into WebVTT) in each
/// language and questions that pause the video at a moment; students answer as they watch and see whether they were right.
/// Teachers see how the class answered.
/// </summary>
public sealed class VideoExtrasService
{
    private readonly IVideoExtrasStore _store;
    private readonly IActivityStore _courses;

    public VideoExtrasService(IVideoExtrasStore store, IActivityStore courses)
    {
        _store = store;
        _courses = courses;
    }

    private async Task<(string? Title, bool Manage, ActivityResult<T>? Error)> AccessAsync<T>(ActivityActor actor, Guid videoId, CancellationToken ct)
    {
        if (await _store.VideoAsync(videoId, ct) is not { } video || await _courses.OfferingAsync(video.OfferingId, ct) is not { } o)
            return (null, false, ActivityResult<T>.NotFound("Video not found."));
        if (actor.Role is "SuperAdmin" or "Admin" or "Faculty")
        {
            var manage = actor.Role == "SuperAdmin" ? actor.TenantId is null || actor.TenantId == o.TenantId
                : (actor.TenantId is null || o.TenantId is null || actor.TenantId == o.TenantId)
                  && ((actor.Role == "Faculty" && o.TeacherUserId == actor.UserId) || (await _courses.DepartmentsOfAsync(actor.UserId, actor.Role, ct)).Contains(o.DepartmentId));
            return manage ? (video.Title, true, null) : (null, false, ActivityResult<T>.Forbidden("You cannot change this course."));
        }
        if (actor.StudentProfileId is not { } s || !await _courses.IsEnrolledAsync(o.OfferingId, s, ct)) return (null, false, ActivityResult<T>.NotFound("Video not found."));
        return (video.Title, false, null);
    }

    public async Task<ActivityResult<VideoExtrasDto>> ExtrasAsync(ActivityActor actor, Guid videoId, CancellationToken ct = default)
    {
        var (title, manage, error) = await AccessAsync<VideoExtrasDto>(actor, videoId, ct);
        if (error is not null) return error;
        var captions = await _store.CaptionsAsync(videoId, ct);
        var questions = (await _store.QuestionsAsync(videoId, ct)).OrderBy(q => q.AtSeconds).ToList();
        var answers = await _store.AnswersAsync(questions.Select(q => q.Id).ToList(), ct);
        return ActivityResult<VideoExtrasDto>.Success(new VideoExtrasDto(videoId, title!, manage,
            captions.OrderByDescending(c => c.IsDefault).ThenBy(c => c.Label).Select(c => new VideoCaptionDto(c.Id, c.Language, c.Label, c.IsDefault)).ToList(),
            questions.Select(q =>
            {
                var mine = actor.StudentProfileId is { } s ? answers.FirstOrDefault(a => a.QuestionId == q.Id && a.StudentProfileId == s) : null;
                var all = answers.Where(a => a.QuestionId == q.Id).ToList();
                var reveal = manage || mine is not null;
                return new VideoQuestionDto(q.Id, q.AtSeconds, q.Question, q.Choices().Select((c, i) => new VideoChoiceDto(i, c.Text, reveal ? c.Correct : null)).ToList(),
                    reveal ? q.Explanation : null, mine?.Choice, mine?.Correct, manage ? all.Count : 0, manage ? all.Count(a => a.Correct) : 0);
            }).ToList()));
    }

    /// <summary>A caption track's WebVTT, for those who may watch the video.</summary>
    public async Task<ActivityResult<string>> CaptionTextAsync(ActivityActor actor, Guid captionId, CancellationToken ct = default)
    {
        if (await _store.CaptionAsync(captionId, ct) is not { } caption) return ActivityResult<string>.NotFound("Captions not found.");
        var (_, _, error) = await AccessAsync<string>(actor, caption.VideoId, ct);
        return error ?? ActivityResult<string>.Success(caption.Vtt);
    }

    public async Task<ActivityResult<VideoCaptionDto>> AddCaptionAsync(ActivityActor actor, Guid videoId, string? language, string? label, string? text, bool isDefault,
        CancellationToken ct = default)
    {
        var (_, manage, error) = await AccessAsync<VideoCaptionDto>(actor, videoId, ct);
        if (error is not null) return error;
        if (!manage) return ActivityResult<VideoCaptionDto>.Forbidden("Only the course's teachers add captions.");
        VideoCaption caption;
        try { caption = new VideoCaption(videoId, language ?? "", label ?? "", text ?? "", isDefault); }
        catch (ArgumentException ex) { return ActivityResult<VideoCaptionDto>.Invalid(ex.Plain()); }
        var existing = await _store.CaptionsAsync(videoId, ct);
        if (existing.Count >= 10) return ActivityResult<VideoCaptionDto>.Invalid("A video has at most 10 caption tracks.");
        // One default track: a new default replaces the old; the first track is the default.
        if (isDefault || existing.Count == 0)
        {
            foreach (var c in existing.Where(c => c.IsDefault)) c.SetDefault(false);
            caption.SetDefault(true);
        }
        _store.Add(caption);
        await _store.SaveChangesAsync(ct);
        return ActivityResult<VideoCaptionDto>.Success(new VideoCaptionDto(caption.Id, caption.Language, caption.Label, caption.IsDefault), 201);
    }

    public async Task<ActivityResult<bool>> RemoveCaptionAsync(ActivityActor actor, Guid captionId, CancellationToken ct = default)
    {
        if (await _store.CaptionAsync(captionId, ct) is not { } caption) return ActivityResult<bool>.NotFound("Captions not found.");
        var (_, manage, error) = await AccessAsync<bool>(actor, caption.VideoId, ct);
        if (error is not null) return error;
        if (!manage) return ActivityResult<bool>.Forbidden("Only the course's teachers add captions.");
        _store.Remove(caption);
        await _store.SaveChangesAsync(ct);
        return ActivityResult<bool>.Success(true);
    }

    public async Task<ActivityResult<Guid>> SaveQuestionAsync(ActivityActor actor, Guid videoId, Guid? questionId, SaveVideoQuestionRequest request, CancellationToken ct = default)
    {
        VideoQuestion question;
        if (questionId is { } id)
        {
            if (await _store.QuestionAsync(id, ct) is not { } existing || existing.VideoId != videoId) return ActivityResult<Guid>.NotFound("Question not found.");
            question = existing;
        }
        else question = new VideoQuestion(videoId);
        var (_, manage, error) = await AccessAsync<Guid>(actor, videoId, ct);
        if (error is not null) return error;
        if (!manage) return ActivityResult<Guid>.Forbidden("Only the course's teachers add questions.");
        try
        {
            question.Update(request?.AtSeconds ?? -1, request?.Question ?? "",
                (request?.Choices ?? []).Select(c => new VideoChoice(c.Text ?? "", c.Correct)).ToList(), request?.Explanation);
        }
        catch (ArgumentException ex) { return ActivityResult<Guid>.Invalid(ex.Plain()); }
        if (questionId is null) _store.Add(question);
        await _store.SaveChangesAsync(ct);
        return ActivityResult<Guid>.Success(question.Id, questionId is null ? 201 : 200);
    }

    public async Task<ActivityResult<bool>> RemoveQuestionAsync(ActivityActor actor, Guid questionId, CancellationToken ct = default)
    {
        if (await _store.QuestionAsync(questionId, ct) is not { } question) return ActivityResult<bool>.NotFound("Question not found.");
        var (_, manage, error) = await AccessAsync<bool>(actor, question.VideoId, ct);
        if (error is not null) return error;
        if (!manage) return ActivityResult<bool>.Forbidden("Only the course's teachers add questions.");
        _store.Remove(question);
        await _store.SaveChangesAsync(ct);
        return ActivityResult<bool>.Success(true);
    }

    /// <summary>A student's answer (the latest one counts), and whether it was right.</summary>
    public async Task<ActivityResult<VideoAnswerDto>> AnswerAsync(ActivityActor actor, Guid questionId, int choice, DateTime now, CancellationToken ct = default)
    {
        if (await _store.QuestionAsync(questionId, ct) is not { } question) return ActivityResult<VideoAnswerDto>.NotFound("Question not found.");
        var (_, manage, error) = await AccessAsync<VideoAnswerDto>(actor, question.VideoId, ct);
        if (error is not null) return error;
        var choices = question.Choices();
        if (choice < 0 || choice >= choices.Count) return ActivityResult<VideoAnswerDto>.Invalid("Choose an answer.");
        var correct = choices[choice].Correct;
        var result = new VideoAnswerDto(correct, choices.ToList().FindIndex(c => c.Correct), question.Explanation);
        if (manage || actor.StudentProfileId is not { } student) return ActivityResult<VideoAnswerDto>.Success(result); // staff try it out: nothing kept
        var answer = (await _store.AnswersAsync([questionId], ct)).FirstOrDefault(a => a.StudentProfileId == student);
        if (answer is null) _store.Add(answer = new VideoQuestionAnswer(questionId, student, now));
        answer.Answer(choice, correct, now);
        await _store.SaveChangesAsync(ct);
        return ActivityResult<VideoAnswerDto>.Success(result);
    }
}
