namespace Tabsan.EduSphere.Web.Helpers;

/// <summary>
/// Plan M19.8: which course, assignment, quiz or activity a portal page is about, so the AI assistant follows the teacher's
/// rule there. Read from the page's own address; the API checks that the student is in that course.
/// </summary>
public static class AiPageContext
{
    private static readonly Dictionary<string, (string Kind, string Parameter)> Pages = new(StringComparer.OrdinalIgnoreCase)
    {
        ["AssignmentSubmission"] = ("Assignment", "assignmentId"),
        ["TakeQuiz"] = ("Quiz", "quizId"),
        ["StartQuiz"] = ("Quiz", "quizId"),
        ["TakeQuizAttempt"] = ("QuizAttempt", "attemptId"),
        ["QuizReview"] = ("QuizAttempt", "attemptId"),
        ["Activity"] = ("Activity", "id"),
        ["WikiPage"] = ("Activity", "activityId"),
        ["ModuleItem"] = ("ModuleItem", "id")
    };

    /// <summary>The page's place; null when it is not about a course.</summary>
    public static (string Kind, Guid Id)? Of(HttpContext context)
    {
        var action = context.GetRouteValue("action") as string ?? "";
        var (kind, parameter) = Pages.TryGetValue(action, out var page) ? page : ("Course", "offeringId");
        var value = context.GetRouteValue(parameter)?.ToString() ?? context.Request.Query[parameter].ToString();
        return Guid.TryParse(value, out var id) && id != Guid.Empty ? (kind, id) : null;
    }
}
