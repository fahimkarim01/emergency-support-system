using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace EmergencySupport.Tests;

public sealed class AppFactory : WebApplicationFactory<Program>
{
    private readonly string _db = Path.Combine(Path.GetTempPath(), $"ess-test-{Guid.NewGuid():N}.db");

    public AppFactory()
    {

        Environment.SetEnvironmentVariable("Database__Provider", "Sqlite");
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", $"Data Source={_db}");
        Environment.SetEnvironmentVariable("Demo__Enabled", "true");
        Environment.SetEnvironmentVariable("Demo__Password", "Test#Password1");
        Environment.SetEnvironmentVariable("RateLimit__AuthPerMinute", "100000");
    }

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder) =>
        builder.UseSetting("environment", "Testing");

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

    public async Task<HttpClient> SignInAsDemoAsync(string role)
    {
        var c = NewClient();
        var token = await TokenAsync(c, "/Account/Login");
        var res = await c.PostAsync("/Account/DemoLogin", new FormUrlEncodedContent(new Dictionary<string, string> { ["role"] = role, ["__RequestVerificationToken"] = token }));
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
}
