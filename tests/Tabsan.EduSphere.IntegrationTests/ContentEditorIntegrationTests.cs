using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Enums;
using Tabsan.EduSphere.Infrastructure.Persistence;
using Tabsan.EduSphere.IntegrationTests.Infrastructure;

namespace Tabsan.EduSphere.IntegrationTests;

/// <summary>
/// The content editor through the real API and database: pictures accepted only when their first bytes are a PNG, JPEG,
/// GIF or WebP and shown again to anyone signed in; lesson text cleaned through the allow-list when it is saved.
/// </summary>
[Collection(EduSphereCollection.Name)]
public class ContentEditorIntegrationTests
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52];
    private readonly EduSphereWebFactory _factory;

    public ContentEditorIntegrationTests(EduSphereWebFactory factory) => _factory = factory;

    private HttpClient Client(string role)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", JwtTestHelper.GenerateToken(role, Guid.NewGuid().ToString()));
        return client;
    }

    private static MultipartFormDataContent Picture(byte[] bytes, string name, string type)
    {
        var part = new ByteArrayContent(bytes);
        part.Headers.ContentType = new MediaTypeHeaderValue(type);
        return new MultipartFormDataContent { { part, "file", name } };
    }

    [Fact]
    public async Task Pictures_AreCheckedByTheirContent_AndShownToAnyoneSignedIn()
    {
        var teacher = Client("Faculty");
        var added = await teacher.PostAsync("api/v1/editor/images", Picture(Png, "chart.png", "image/png"));
        Assert.Equal(HttpStatusCode.Created, added.StatusCode);
        using var doc = JsonDocument.Parse(await added.Content.ReadAsStringAsync());
        var id = doc.RootElement.GetProperty("id").GetGuid();
        Assert.Equal($"/Portal/EditorImage/{id}", doc.RootElement.GetProperty("url").GetString());

        var shown = await Client("Student").GetAsync($"api/v1/editor/images/{id}");
        Assert.Equal(HttpStatusCode.OK, shown.StatusCode);
        Assert.Equal("image/png", shown.Content.Headers.ContentType!.MediaType);
        Assert.Equal(Png, await shown.Content.ReadAsByteArrayAsync());
        Assert.Equal("nosniff", shown.Headers.GetValues("X-Content-Type-Options").Single());

        // A page saved as a picture, or an SVG, is refused whatever its name says.
        var html = "<html><script>alert(1)</script></html>"u8.ToArray();
        Assert.Equal(HttpStatusCode.BadRequest, (await teacher.PostAsync("api/v1/editor/images", Picture(html, "chart.png", "image/png"))).StatusCode);
        var svg = "<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert(1)</script></svg>"u8.ToArray();
        Assert.Equal(HttpStatusCode.BadRequest, (await teacher.PostAsync("api/v1/editor/images", Picture(svg, "chart.svg", "image/svg+xml"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await teacher.GetAsync($"api/v1/editor/images/{Guid.NewGuid()}")).StatusCode);

        var anonymous = _factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync($"api/v1/editor/images/{id}")).StatusCode);
    }

    [Fact]
    public async Task LessonText_IsCleanedWhenSaved()
    {
        Guid offeringId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var s = Guid.NewGuid().ToString("N")[..6];
            var department = new Department($"Editor Dept {s}", $"ED{s}", InstitutionType.School);
            var semester = new Semester($"Editor Term {s}", DateTime.UtcNow.Date.AddDays(-10), DateTime.UtcNow.Date.AddDays(80));
            var course = new Course($"Editor Course {s}", $"EC{s}".ToUpperInvariant(), 3, department.Id);
            var offering = new CourseOffering(course.Id, semester.Id, 40);
            offering.SetInstitutionScope(InstitutionType.School, null, null);
            db.AddRange(department, semester, course, offering);
            await db.SaveChangesAsync();
            offeringId = offering.Id;
        }

        var teacher = Client("Faculty");
        var created = await teacher.PostAsJsonAsync("api/v1/lms/module", new
        {
            offeringId, title = "Fractions", weekNumber = 1,
            body = "<h2>Halves</h2><p onclick=\"steal()\">Half is <math><mfrac><mn>1</mn><mn>2</mn></mfrac></math>.</p><script>alert(1)</script>"
                   + "<p><a href=\"javascript:alert(2)\">Bad link</a> <img src=\"https://example.org/pie.png\" alt=\"A pie\" onerror=\"alert(3)\"></p>"
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var modules = await teacher.GetFromJsonAsync<JsonElement>($"api/v1/lms/modules/{offeringId}");
        var body = modules.EnumerateArray().Single().GetProperty("body").GetString();
        Assert.Equal("<h2>Halves</h2><p>Half is <math><mfrac><mn>1</mn><mn>2</mn></mfrac></math>.</p>"
                     + "<p><a>Bad link</a> <img src=\"https://example.org/pie.png\" alt=\"A pie\"></p>", body);
    }
}
