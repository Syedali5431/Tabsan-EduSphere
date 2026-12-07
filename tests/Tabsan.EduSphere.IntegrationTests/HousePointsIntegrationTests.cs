using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Tabsan.EduSphere.Domain.Academic;
using Tabsan.EduSphere.Domain.Enums;
using Tabsan.EduSphere.Domain.Identity;
using Tabsan.EduSphere.Domain.Tenancy;
using Tabsan.EduSphere.Infrastructure.Persistence;
using Tabsan.EduSphere.IntegrationTests.Infrastructure;

namespace Tabsan.EduSphere.IntegrationTests;

/// <summary>House points through the real API and database, inside one school: houses, members, sorting, points and the board.</summary>
[Collection(EduSphereCollection.Name)]
public class HousePointsIntegrationTests
{
    private readonly EduSphereWebFactory _factory;

    public HousePointsIntegrationTests(EduSphereWebFactory factory) => _factory = factory;

    private sealed record Seed(Guid Tenant, Guid Campus, Guid TeacherId, Guid MumId, Guid[] Users, Guid[] Profiles, string[] Numbers);

    private async Task<Seed> SeedAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var s = Guid.NewGuid().ToString("N")[..6];
        var role = (string name) => db.Roles.First(r => r.Name == name).Id;
        var tenant = new Tenant($"HPT{s}", $"House School {s}");
        var campus = new Campus(tenant.Id, $"HPC{s}", $"Main {s}");
        var dept = new Department($"HP Classes {s}", $"HPD{s}", InstitutionType.School);
        dept.SetTenantCampus(tenant.Id, campus.Id);
        var program = new AcademicProgram($"HP Program {s}", $"HPP{s}", dept.Id, 10);
        var teacher = new User($"hp_t_{s}", "integration-hash", role("Faculty"), $"hp_t_{s}@tabsan.local");
        var mum = new User($"hp_mum_{s}", "integration-hash", role("Parent"), $"hp_mum_{s}@tabsan.local");
        db.AddRange(tenant, campus, dept, program, teacher, mum);
        var users = new List<Guid>();
        var profiles = new List<Guid>();
        var numbers = new List<string>();
        for (var i = 0; i < 5; i++)
        {
            var u = new User($"hp_{i}_{s}", "integration-hash", role("Student"), $"hp_{i}_{s}@tabsan.local");
            u.UpdateFullName($"Pupil {i} {s}");
            var p = new StudentProfile(u.Id, $"HP-{s}-{i}", program.Id, dept.Id, DateTime.UtcNow.Date.AddYears(-1));
            db.AddRange(u, p);
            users.Add(u.Id);
            profiles.Add(p.Id);
            numbers.Add(p.RegistrationNumber);
        }
        db.Add(new ParentStudentLink(mum.Id, profiles[0], "Mother"));
        await db.SaveChangesAsync();
        return new Seed(tenant.Id, campus.Id, teacher.Id, mum.Id, users.ToArray(), profiles.ToArray(), numbers.ToArray());
    }

    private HttpClient Client(string role, Guid userId, Seed seed, Guid? studentProfileId = null)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", JwtTestHelper.GenerateToken(role, userId.ToString(),
            studentProfileId: studentProfileId?.ToString(), tenantId: seed.Tenant.ToString(), campusId: seed.Campus.ToString()));
        return client;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"{(int)response.StatusCode}: {text}");
        return string.IsNullOrWhiteSpace(text) ? default : JsonDocument.Parse(text).RootElement.Clone();
    }

    [Fact]
    public async Task Houses_Members_Points_AndTheBoard()
    {
        var seed = await SeedAsync();
        var admin = Client("Admin", Guid.NewGuid(), seed);
        var teacher = Client("Faculty", seed.TeacherId, seed);

        Assert.Equal(HttpStatusCode.Forbidden, (await teacher.PostAsJsonAsync("api/v1/house-points/houses", new { name = "Red", colour = "#DC2626" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("api/v1/house-points/houses", new { name = "Red", colour = "red" })).StatusCode);
        var red = (await Json(await admin.PostAsJsonAsync("api/v1/house-points/houses", new { name = "Red", colour = "#dc2626", motto = "Courage" }), HttpStatusCode.Created)).GetProperty("id").GetGuid();
        var blue = (await Json(await admin.PostAsJsonAsync("api/v1/house-points/houses", new { name = "Blue", colour = "#2563EB" }), HttpStatusCode.Created)).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync("api/v1/house-points/houses", new { name = "red" })).StatusCode);

        // Two by registration number (one unknown), then the rest sorted evenly.
        var assigned = await Json(await admin.PostAsJsonAsync("api/v1/house-points/members", new { houseId = red, registrationNumbers = new[] { seed.Numbers[0], seed.Numbers[1], "NOPE-1" } }));
        Assert.Equal(2, assigned.GetProperty("awarded").GetInt32());
        Assert.Single(assigned.GetProperty("skipped").EnumerateArray());
        var board = await Json(await admin.GetAsync("api/v1/house-points"));
        Assert.Equal(3, board.GetProperty("unassigned").GetInt32());
        Assert.Equal(3, (await Json(await admin.PostAsync("api/v1/house-points/sort", null))).GetInt32());
        var houses = (await Json(await admin.GetAsync("api/v1/house-points"))).GetProperty("houses").EnumerateArray().ToDictionary(h => h.GetProperty("name").GetString()!, h => h.GetProperty("members").GetInt32());
        Assert.Equal((2, 3), (houses["Red"], houses["Blue"])); // Blue was empty, so it got two first, then one more each turn

        // Points to students (for their house) and to a whole house.
        var given = await Json(await teacher.PostAsJsonAsync("api/v1/house-points/awards", new { studentProfileIds = new[] { seed.Profiles[0], seed.Profiles[1] }, points = 5, reason = "Helping at lunch" }), HttpStatusCode.Created);
        Assert.Equal(2, given.GetProperty("awarded").GetInt32());
        await Json(await teacher.PostAsJsonAsync("api/v1/house-points/awards", new { houseId = blue, points = 20, reason = "Won the relay" }), HttpStatusCode.Created);
        Assert.Equal(HttpStatusCode.BadRequest, (await teacher.PostAsJsonAsync("api/v1/house-points/awards", new { houseId = blue, points = 0, reason = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await teacher.PostAsJsonAsync("api/v1/house-points/awards", new { houseId = blue, points = 5, reason = " " })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client("Student", seed.Users[2], seed, seed.Profiles[2]).PostAsJsonAsync("api/v1/house-points/awards", new { houseId = blue, points = 5, reason = "Me" })).StatusCode);

        var after = await Json(await teacher.GetAsync("api/v1/house-points"));
        var top = after.GetProperty("houses")[0];
        Assert.Equal(("Blue", 20), (top.GetProperty("name").GetString(), top.GetProperty("points").GetInt32()));
        Assert.Equal(10, after.GetProperty("houses")[1].GetProperty("points").GetInt32());
        var relay = after.GetProperty("recent").EnumerateArray().First(a => a.GetProperty("reason").GetString() == "Won the relay");
        Assert.True(relay.GetProperty("canRemove").GetBoolean());

        // The student and the parent see the house and points.
        var mine = (await Json(await Client("Student", seed.Users[0], seed, seed.Profiles[0]).GetAsync("api/v1/house-points/mine"))).EnumerateArray().Single();
        Assert.Equal(("Red", 10, 5, 2), (mine.GetProperty("house").GetString(), mine.GetProperty("housePoints").GetInt32(), mine.GetProperty("myPoints").GetInt32(), mine.GetProperty("rank").GetInt32()));
        var child = (await Json(await Client("Parent", seed.MumId, seed).GetAsync("api/v1/house-points/mine"))).EnumerateArray().Single();
        Assert.Equal(seed.Profiles[0], child.GetProperty("studentProfileId").GetGuid());
        var members = await Json(await teacher.GetAsync($"api/v1/house-points/houses/{red}/members"));
        Assert.Equal(5, members[0].GetProperty("points").GetInt32());

        // Taking points back: another teacher cannot; the giver can.
        var relayId = relay.GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.Forbidden, (await Client("Faculty", Guid.NewGuid(), seed).DeleteAsync($"api/v1/house-points/awards/{relayId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await teacher.DeleteAsync($"api/v1/house-points/awards/{relayId}")).StatusCode);
        Assert.Equal("Red", (await Json(await teacher.GetAsync("api/v1/house-points"))).GetProperty("houses")[0].GetProperty("name").GetString());
    }
}
