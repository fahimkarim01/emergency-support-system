using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace EmergencySupport.Tests;

public sealed class AppFactory : WebApplicationFactory<Program>
{
    private readonly string _db = Path.Combine(Path.GetTempPath(), $"ess-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.UseSetting("environment", "Testing");
        builder.UseSetting("Database:Provider", "Sqlite");
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_db}");
        builder.UseSetting("Demo:Enabled", "true");
        builder.UseSetting("Demo:Background", "false");
        builder.UseSetting("RateLimit:AuthPerMinute", "100000");
    }
    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EmergencySupport.Data.AppDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<EmergencySupport.Core.Entities.AppUser>>();
        new EmergencySupport.Data.Seed.ActivityGenerator(db, users).TickAsync(DateTime.UtcNow, true).GetAwaiter().GetResult();
        return host;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { File.Delete(_db); } catch {  }
    }

    public HttpClient NewClient() => CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });

    public static async Task<string> CsrfAsync(HttpClient c)
    {
        using var doc = JsonDocument.Parse(await c.GetStringAsync("/api/v1/session"));
        return doc.RootElement.GetProperty("csrf").GetString()!;
    }

    public static async Task<HttpResponseMessage> PostAsync(HttpClient c, string url, object? body = null, string? csrf = null)
    {
        csrf ??= await CsrfAsync(c);
        var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body ?? new { }) };
        req.Headers.Add("RequestVerificationToken", csrf);
        return await c.SendAsync(req);
    }

    public async Task<HttpClient> StartDemoAsync(string role)
    {
        var c = NewClient();
        var res = await PostAsync(c, "/api/v1/demo/start", new { role });
        Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);
        return c;
    }
}

public class WebTests(AppFactory factory) : IClassFixture<AppFactory>
{
    [Theory]
    [InlineData("/")]
    [InlineData("/health")]
    [InlineData("/api/v1/session")]
    [InlineData("/api/v1/meta/numbers")]
    [InlineData("/api/v1/meta/locations")]
    public async Task Public_endpoints_load(string url)
    {
        var res = await factory.NewClient().GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task Deep_links_fall_back_to_the_app_shell()
    {
        var res = await factory.NewClient().GetAsync("/app/requests/12");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Contains("text/html", res.Content.Headers.ContentType!.ToString());
    }

    [Fact]
    public async Task The_emergency_numbers_list_has_the_verified_government_numbers()
    {
        var json = await factory.NewClient().GetStringAsync("/api/v1/meta/numbers");
        foreach (var n in new[] { "999", "102", "109", "1098", "16263", "333", "1090" }) Assert.Contains($"\"{n}\"", json);
    }

    [Theory]
    [InlineData("/api/v1/incidents")]
    [InlineData("/api/v1/operator/summary")]
    [InlineData("/api/v1/operator/queue")]
    [InlineData("/api/v1/responder/home")]
    [InlineData("/api/v1/admin/report")]
    [InlineData("/api/v1/notifications/summary")]
    public async Task Protected_endpoints_return_401_when_anonymous(string url)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.NewClient().GetAsync(url)).StatusCode);
    }

    [Theory]
    [InlineData("citizen", "/api/v1/incidents", true)]
    [InlineData("citizen", "/api/v1/operator/queue", false)]
    [InlineData("citizen", "/api/v1/admin/report", false)]
    [InlineData("citizen", "/api/v1/responder/home", false)]
    [InlineData("operator", "/api/v1/operator/queue", true)]
    [InlineData("operator", "/api/v1/admin/report", false)]
    [InlineData("operator", "/api/v1/incidents", false)]
    [InlineData("responder", "/api/v1/responder/home", true)]
    [InlineData("responder", "/api/v1/operator/queue", false)]
    public async Task Role_access_matrix(string role, string url, bool allowed)
    {
        var c = await factory.StartDemoAsync(role);
        var res = await c.GetAsync(url);
        if (allowed) Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        else Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task Posting_without_an_antiforgery_token_is_rejected()
    {
        var c = await factory.StartDemoAsync("citizen");
        var res = await c.PostAsync("/api/v1/incidents", JsonContent.Create(new { category = "Fire" }));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task Mutations_are_not_reachable_with_GET()
    {
        var c = await factory.StartDemoAsync("operator");
        Assert.Contains((await c.GetAsync("/api/v1/operator/incidents/1/close")).StatusCode, new[] { HttpStatusCode.MethodNotAllowed, HttpStatusCode.NotFound });
    }

    [Fact]
    public async Task Demo_sessions_are_signed_in_server_side_and_expire_in_thirty_minutes()
    {
        var c = factory.NewClient();
        Assert.Equal(HttpStatusCode.NoContent, (await AppFactory.PostAsync(c, "/api/v1/demo/start", new { role = "operator" })).StatusCode);
        var session = JsonDocument.Parse(await c.GetStringAsync("/api/v1/session")).RootElement;
        Assert.True(session.GetProperty("user").GetProperty("demo").GetBoolean());
        Assert.Equal("Operator", session.GetProperty("user").GetProperty("role").GetString());
        var expires = session.GetProperty("user").GetProperty("expiresAtUtc").GetDateTimeOffset();
        Assert.InRange((expires - DateTimeOffset.UtcNow).TotalMinutes, 28, 31);
    }

    [Fact]
    public async Task Demo_start_rejects_unknown_and_privileged_roles()
    {
        var c = factory.NewClient();
        foreach (var role in new[] { "admin", "root", "" })
            Assert.Equal(HttpStatusCode.BadRequest, (await AppFactory.PostAsync(c, "/api/v1/demo/start", new { role })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/v1/admin/report")).StatusCode);
    }

    [Fact]
    public async Task Demo_accounts_cannot_be_edited_or_have_their_password_changed()
    {
        var c = await factory.StartDemoAsync("citizen");
        Assert.Equal(HttpStatusCode.Forbidden, (await AppFactory.PostAsync(c, "/api/v1/profile/password", new { current = "x", @new = "Newpass123" })).StatusCode);
        var put = new HttpRequestMessage(HttpMethod.Put, "/api/v1/profile") { Content = JsonContent.Create(new { fullName = "Hacker", phone = "01712345678", address = "" }) };
        put.Headers.Add("RequestVerificationToken", await AppFactory.CsrfAsync(c));
        Assert.Equal(HttpStatusCode.Forbidden, (await c.SendAsync(put)).StatusCode);
    }

    [Fact]
    public async Task A_citizen_cannot_open_an_incident_that_is_not_theirs()
    {
        var op = await factory.StartDemoAsync("operator");
        var queue = JsonDocument.Parse(await op.GetStringAsync("/api/v1/operator/queue?view=open")).RootElement.GetProperty("items");
        var citizen = await factory.StartDemoAsync("citizen");
        var mine = JsonDocument.Parse(await citizen.GetStringAsync("/api/v1/incidents?view=all")).RootElement.GetProperty("items")
            .EnumerateArray().Select(i => i.GetProperty("id").GetInt32()).ToHashSet();
        var foreign = queue.EnumerateArray().Select(i => i.GetProperty("id").GetInt32()).First(i => !mine.Contains(i));
        Assert.Equal(HttpStatusCode.NotFound, (await citizen.GetAsync($"/api/v1/incidents/{foreign}")).StatusCode);
    }

    [Fact]
    public async Task A_demo_operator_never_sees_incidents_from_real_accounts()
    {
        var real = factory.NewClient();
        var email = $"real{Guid.NewGuid():N}@example.com";
        var reg = await AppFactory.PostAsync(real, "/api/v1/auth/register", new { fullName = "Real Person", email, phone = "01712345678", password = "Strong1234" });
        Assert.Equal(HttpStatusCode.NoContent, reg.StatusCode);
        var created = await AppFactory.PostAsync(real, "/api/v1/incidents", new { category = "Fire", inDanger = false, description = "Real fire report from a real person", addressText = "Mirpur 10", latitude = 23.8069, longitude = 90.3687, contactPhone = "01712345678" });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var id = JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetInt32();

        var demoOp = await factory.StartDemoAsync("operator");
        var queue = await demoOp.GetStringAsync("/api/v1/operator/queue?view=all&q=Real%20Person");
        Assert.DoesNotContain("Real Person", queue);
        Assert.Equal(HttpStatusCode.NotFound, (await demoOp.GetAsync($"/api/v1/operator/incidents/{id}")).StatusCode);
        foreach (var action in new[] { "triage", "offer", "unassign", "reject", "close", "note" })
            Assert.Equal(HttpStatusCode.NotFound, (await AppFactory.PostAsync(demoOp, $"/api/v1/operator/incidents/{id}/{action}", new { category = "Fire", priority = "High", responderId = 1, reason = "x", note = "x" })).StatusCode);
    }

    [Fact]
    public async Task Security_headers_are_present()
    {
        var res = await factory.NewClient().GetAsync("/");
        var csp = string.Join(";", res.Headers.GetValues("Content-Security-Policy"));
        Assert.Contains("script-src 'self'", csp);
        Assert.Equal("nosniff", res.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.False(res.Headers.Contains("X-Powered-By"));
    }

    [Fact]
    public async Task Wrong_password_gives_a_generic_error()
    {
        var c = factory.NewClient();
        var res = await AppFactory.PostAsync(c, "/api/v1/auth/login", new { email = "citizen@demo.example", password = "definitely-wrong1", remember = false });
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
        Assert.Contains("bad_credentials", await res.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Real_accounts_are_locked_out_after_repeated_failures()
    {
        var c = factory.NewClient();
        var email = $"lock{Guid.NewGuid():N}@example.com";
        await AppFactory.PostAsync(c, "/api/v1/auth/register", new { fullName = "Lock Test", email, phone = "01712345678", password = "Strong1234" });
        await AppFactory.PostAsync(c, "/api/v1/auth/logout");
        var other = factory.NewClient();
        for (var i = 0; i < 5; i++) await AppFactory.PostAsync(other, "/api/v1/auth/login", new { email, password = "wrong-password-1", remember = false });
        var res = await AppFactory.PostAsync(other, "/api/v1/auth/login", new { email, password = "Strong1234", remember = false });
        Assert.Equal(423, (int)res.StatusCode);
    }

    [Fact]
    public async Task Registration_validates_input_and_rejects_duplicates()
    {
        var c = factory.NewClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await AppFactory.PostAsync(c, "/api/v1/auth/register", new { fullName = "A", email = "nope", phone = "123", password = "short" })).StatusCode);
        var email = $"dup{Guid.NewGuid():N}@example.com";
        var body = new { fullName = "Dup Person", email, phone = "01812345678", password = "Strong1234" };
        Assert.Equal(HttpStatusCode.NoContent, (await AppFactory.PostAsync(c, "/api/v1/auth/register", body)).StatusCode);
        var dup = await AppFactory.PostAsync(factory.NewClient(), "/api/v1/auth/register", body);
        Assert.Equal(HttpStatusCode.Conflict, dup.StatusCode);
        Assert.Contains("email_taken", await dup.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task A_citizen_can_report_an_emergency_and_an_operator_can_send_help()
    {
        var citizen = await factory.StartDemoAsync("citizen");
        var res = await AppFactory.PostAsync(citizen, "/api/v1/incidents", new
        {
            category = "WaterRescue", inDanger = true, description = "A child fell into the pond near the school", addressText = "Savar Bazar", division = "Dhaka", district = "Dhaka",
            latitude = 23.8583, longitude = 90.2667, contactPhone = "01712345678"
        });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var id = JsonDocument.Parse(await res.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetInt32();
        var detail = JsonDocument.Parse(await citizen.GetStringAsync($"/api/v1/incidents/{id}")).RootElement;
        Assert.Equal("Submitted", detail.GetProperty("status").GetString());
        Assert.Equal("Critical", detail.GetProperty("priority").GetString());

        var op = await factory.StartDemoAsync("operator");
        Assert.Equal(HttpStatusCode.NoContent, (await AppFactory.PostAsync(op, $"/api/v1/operator/incidents/{id}/triage", new { category = "WaterRescue", priority = "Critical", note = "Confirmed" })).StatusCode);
        var opened = JsonDocument.Parse(await op.GetStringAsync($"/api/v1/operator/incidents/{id}")).RootElement;
        Assert.True(opened.GetProperty("canOffer").GetBoolean());
        var first = opened.GetProperty("options").EnumerateArray().First().GetProperty("profileId").GetInt32();
        Assert.Equal(HttpStatusCode.NoContent, (await AppFactory.PostAsync(op, $"/api/v1/operator/incidents/{id}/offer", new { responderId = first })).StatusCode);
    }

    [Fact]
    public async Task Invalid_reports_are_rejected_with_a_problem_code()
    {
        var c = await factory.StartDemoAsync("citizen");
        var res = await AppFactory.PostAsync(c, "/api/v1/incidents", new { category = "Fire", description = "x", contactPhone = "" });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Contains("\"code\"", await res.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task The_map_api_is_restricted_to_operations_staff()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.NewClient().GetAsync("/api/v1/operator/map")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await factory.StartDemoAsync("citizen")).GetAsync("/api/v1/operator/map")).StatusCode);
        var ok = await (await factory.StartDemoAsync("operator")).GetAsync("/api/v1/operator/map");
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        var json = await ok.Content.ReadAsStringAsync();
        Assert.Contains("\"incidents\"", json);
        Assert.Contains("\"responders\"", json);
    }
}
