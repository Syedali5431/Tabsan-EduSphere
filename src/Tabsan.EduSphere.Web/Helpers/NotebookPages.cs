namespace Tabsan.EduSphere.Web.Helpers;

/// <summary>Plan M19.13: the pages of a course on which students have the Notes button — not while they take a quiz.</summary>
public static class NotebookPages
{
    private static readonly HashSet<string> Actions = new(StringComparer.OrdinalIgnoreCase)
    {
        "CourseLms", "CourseMaterial", "ModuleItem", "Activities", "Activity", "Lesson", "WikiPage", "Assignments", "AssignmentSubmission", "QuizReview",
        "Discussion", "DiscussionThread", "DiscussionThreadDetail", "Announcements", "LiveClasses", "RubricView", "MyOutcomes"
    };

    public static bool Shows(HttpContext context)
        => context.Request.RouteValues["controller"] as string == "Portal" && context.Request.RouteValues["action"] is string action && Actions.Contains(action) && HttpMethods.IsGet(context.Request.Method);
}
