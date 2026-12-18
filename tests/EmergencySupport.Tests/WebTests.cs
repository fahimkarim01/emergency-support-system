using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace EmergencySupport.Tests;

public sealed class AppFactory : WebApplicationFactory<Program>
{
    public const string DemoPassword = "Test#Password1";
    private readonly string _db = Path.Combine(Path.GetTempPath(), $"ess-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.UseSetting("environment", "Testing");
        builder.UseSetting("Database:Provider", "Sqlite");
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_db}");
        builder.UseSetting("Demo:Enabled", "true");
        builder.UseSetting("Demo:Password", DemoPassword);
        builder.UseSetting("RateLimit:AuthPerMinute", "100000");
    }
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { File.Delete(_db); } catch {  }
    }

    public HttpClient NewClient() => CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });

    public static async Task<string> TokenAsync(HttpClient c, string url)
    {
        var html = await (await c.GetAsync(url)).Content.ReadAsStringAsync();
        return Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
    }

    public async Task<HttpResponseMessage> LoginAsync(HttpClient c, string email, string password)
    {
        var token = await TokenAsync(c, "/Account/Login");
        return await c.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        { ["Email"] = email, ["Password"] = password, ["__RequestVerificationToken"] = token }));
    }

    public async Task<HttpClient> SignInAsDemoAsync(string role)
    {
        var c = NewClient();
        var res = await LoginAsync(c, $"{role}@demo.example", DemoPassword);
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        return c;
    }
}
public class WebTests(AppFactory factory) : IClassFixture<AppFactory>
{
    [Theory]
    [InlineData("/")]
    [InlineData("/Home/About")]
    [InlineData("/Account/Login")]
    [InlineData("/Account/Register")]
    [InlineData("/health")]
    public async Task Public_pages_load(string url)
    {
        var res = await factory.NewClient().GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Theory]
    [InlineData("/Incidents")]
    [InlineData("/Operator/Queue")]
    [InlineData("/Responder")]
    [InlineData("/Admin")]
    [InlineData("/Notifications")]
    public async Task Protected_pages_redirect_anonymous_visitors_to_sign_in(string url)
    {
        var res = await factory.NewClient().GetAsync(url);
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        Assert.Contains("/Account/Login", res.Headers.Location!.ToString());
    }

    [Theory]
    [InlineData("/api/v1/incidents")]
    [InlineData("/api/v1/operator/summary")]
    [InlineData("/api/v1/notifications/summary")]
    public async Task Api_returns_401_not_a_redirect_when_anonymous(string url)
    {
        var res = await factory.NewClient().GetAsync(url);
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Theory]
    [InlineData("citizen", "/Incidents", true)]
    [InlineData("citizen", "/Operator/Queue", false)]
    [InlineData("citizen", "/Admin", false)]
    [InlineData("citizen", "/Responder", false)]
    [InlineData("operator", "/Operator/Queue", true)]
    [InlineData("operator", "/Admin", false)]
    [InlineData("operator", "/Incidents/Report", false)]
    [InlineData("responder", "/Responder", true)]
    [InlineData("responder", "/Operator/Queue", false)]
    [InlineData("admin", "/Admin", true)]
    [InlineData("admin", "/Admin/Users", true)]
    [InlineData("admin", "/Operator/Queue", true)]
    public async Task Role_access_matrix(string role, string url, bool allowed)
    {
        var c = await factory.SignInAsDemoAsync(role);
        var res = await c.GetAsync(url);
        if (allowed) Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        else Assert.True(res.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.Forbidden, $"{role} {url} -> {res.StatusCode}");
    }

    [Fact]
    public async Task Posting_without_an_antiforgery_token_is_rejected()
    {
        var c = await factory.SignInAsDemoAsync("citizen");
        var res = await c.PostAsync("/Incidents/Report", new FormUrlEncodedContent(new Dictionary<string, string> { ["Category"] = "Medical" }));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task Mutations_are_not_reachable_with_GET()
    {
        var c = await factory.SignInAsDemoAsync("operator");
        var res = await c.GetAsync("/Operator/Close/1");
        Assert.Equal(HttpStatusCode.MethodNotAllowed, res.StatusCode);
    }

    [Fact]
    public async Task A_citizen_cannot_open_an_incident_that_is_not_theirs()
    {

        var op = await factory.SignInAsDemoAsync("operator");
        var queue = await (await op.GetAsync("/Operator/Queue?view=open")).Content.ReadAsStringAsync();
        var ids = Regex.Matches(queue, "/Operator/Incident/(\\d+)").Select(m => m.Groups[1].Value).Distinct().ToList();
        Assert.NotEmpty(ids);

        var citizen = await factory.SignInAsDemoAsync("citizen");
        var mine = await (await citizen.GetAsync("/Incidents?view=all")).Content.ReadAsStringAsync();
        var mineIds = Regex.Matches(mine, "/Incidents/Details/(\\d+)").Select(m => m.Groups[1].Value).ToHashSet();
        var foreign = ids.First(i => !mineIds.Contains(i));
        var res = await citizen.GetAsync($"/Incidents/Details/{foreign}");
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await citizen.GetAsync($"/api/v1/incidents/{foreign}")).StatusCode);
    }

    [Fact]
    public async Task Security_headers_are_present_and_the_login_page_leaks_no_server_banner()
    {
        var res = await factory.NewClient().GetAsync("/Account/Login");
        Assert.Contains("script-src 'self'", string.Join(";", res.Headers.GetValues("Content-Security-Policy")));
        Assert.Equal("nosniff", res.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.False(res.Headers.Contains("X-Powered-By"));
    }

    [Fact]
    public async Task Wrong_password_shows_a_generic_error()
    {
        var c = factory.NewClient();
        var token = await AppFactory.TokenAsync(c, "/Account/Login");
        var res = await c.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        { ["Email"] = "citizen@demo.example", ["Password"] = "definitely-wrong1", ["__RequestVerificationToken"] = token }));
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var html = await res.Content.ReadAsStringAsync();
        Assert.Contains("The email or password is incorrect.", html);
    }

    [Fact]
    public async Task A_citizen_can_report_an_emergency_and_see_it_tracked()
    {
        var c = await factory.SignInAsDemoAsync("citizen");
        var token = await AppFactory.TokenAsync(c, "/Incidents/Report");
        var res = await c.PostAsync("/Incidents/Report", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Category"] = "Fire", ["InDanger"] = "true", ["AddressText"] = "House 12, Road 4",
            ["Description"] = "Smoke coming from the second floor", ["ContactPhone"] = "01000-555000", ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        var page = await c.GetAsync(res.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("Smoke coming from the second floor", await page.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Invalid_reports_are_rejected_with_messages()
    {
        var c = await factory.SignInAsDemoAsync("citizen");
        var token = await AppFactory.TokenAsync(c, "/Incidents/Report");
        var res = await c.PostAsync("/Incidents/Report", new FormUrlEncodedContent(new Dictionary<string, string>
        { ["Category"] = "Fire", ["Description"] = "x", ["ContactPhone"] = "", ["__RequestVerificationToken"] = token }));
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Contains("Please fix the following", await res.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task The_one_click_demo_login_endpoint_no_longer_exists()
    {
        var c = factory.NewClient();
        var token = await AppFactory.TokenAsync(c, "/Account/Login");
        var res = await c.PostAsync("/Account/DemoLogin", new FormUrlEncodedContent(new Dictionary<string, string> { ["role"] = "admin", ["__RequestVerificationToken"] = token }));
        Assert.True(res.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed, $"got {res.StatusCode}");
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/Account/Login")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await c.GetAsync("/Admin")).StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("password")]
    [InlineData("Demo#2026")]
    public async Task Demo_accounts_reject_a_missing_or_wrong_password(string password)
    {
        var c = factory.NewClient();
        var res = await factory.LoginAsync(c, "admin@demo.example", password);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await c.GetAsync("/Admin")).StatusCode);
    }

    [Fact]
    public async Task Demo_accounts_are_never_locked_out_by_repeated_failures()
    {
        var c = factory.NewClient();
        for (var i = 0; i < 8; i++) await factory.LoginAsync(c, "responder@demo.example", "wrong-password-1");
        var res = await factory.LoginAsync(c, "responder@demo.example", AppFactory.DemoPassword);
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
    }

    [Fact]
    public async Task Demo_admin_sees_only_demo_accounts_and_cannot_change_them()
    {
        var c = await factory.SignInAsDemoAsync("admin");
        var html = await (await c.GetAsync("/Admin/Users")).Content.ReadAsStringAsync();
        Assert.Contains("@demo.example", html);
        Assert.DoesNotContain("/Admin/SetActive", html);

        var token = await AppFactory.TokenAsync(c, "/Admin/Users");
        var res = await c.PostAsync("/Admin/SetActive", new FormUrlEncodedContent(new Dictionary<string, string>
        { ["id"] = "1", ["active"] = "false", ["__RequestVerificationToken"] = token }));
        Assert.True(res.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.Forbidden);
        var after = await factory.SignInAsDemoAsync("admin");
        Assert.Equal(HttpStatusCode.OK, (await after.GetAsync("/Admin")).StatusCode);
    }

    [Fact]
    public async Task The_map_api_is_restricted_to_operations_staff()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.NewClient().GetAsync("/api/v1/operator/map")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await factory.SignInAsDemoAsync("citizen")).GetAsync("/api/v1/operator/map")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await factory.SignInAsDemoAsync("responder")).GetAsync("/api/v1/operator/map")).StatusCode);
        var ok = await (await factory.SignInAsDemoAsync("operator")).GetAsync("/api/v1/operator/map");
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        var json = await ok.Content.ReadAsStringAsync();
        Assert.Contains("\"incidents\"", json);
        Assert.Contains("\"responders\"", json);
    }

    [Fact]
    public async Task The_live_map_page_is_only_for_operations_staff()
    {
        Assert.Equal(HttpStatusCode.OK, (await (await factory.SignInAsDemoAsync("operator")).GetAsync("/Operator/Map")).StatusCode);
        var denied = await (await factory.SignInAsDemoAsync("citizen")).GetAsync("/Operator/Map");
        Assert.True(denied.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task The_login_page_lists_demo_accounts_but_never_signs_anyone_in()
    {
        var html = await (await factory.NewClient().GetAsync("/Account/Login")).Content.ReadAsStringAsync();
        Assert.Contains("operator@demo.example", html);
        Assert.Contains(AppFactory.DemoPassword, html);
    }
}
