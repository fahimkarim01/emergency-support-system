using EmergencySupport.Core;
using EmergencySupport.Core.Entities;
using EmergencySupport.Data;
using EmergencySupport.Data.Seed;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EmergencySupport.Tests;

public class DemoSeedTests(AppFactory factory) : IClassFixture<AppFactory>
{
    private async Task<T> WithDbAsync<T>(Func<AppDbContext, UserManager<AppUser>, Task<T>> body)
    {
        factory.NewClient();
        using var scope = factory.Services.CreateScope();
        return await body(scope.ServiceProvider.GetRequiredService<AppDbContext>(), scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>());
    }

    [Fact]
    public async Task Nobody_has_two_active_assignments()
    {
        var (byResponder, byIncident) = await WithDbAsync(async (db, _) =>
        {
            var active = Assignment.ActiveStatuses;
            var rows = await db.Assignments.Where(a => active.Contains(a.Status)).Select(a => new { a.ResponderId, a.IncidentId }).ToListAsync();
            return (rows.GroupBy(r => r.ResponderId).Select(g => g.Count()).DefaultIfEmpty(0).Max(), rows.GroupBy(r => r.IncidentId).Select(g => g.Count()).DefaultIfEmpty(0).Max());
        });
        Assert.InRange(byResponder, 0, 1);
        Assert.InRange(byIncident, 0, 1);
    }

    [Fact]
    public async Task Sample_people_cover_every_role_and_cannot_sign_in_with_a_password()
    {
        var (users, roles) = await WithDbAsync(async (db, um) =>
        {
            var all = await db.Users.Where(u => u.IsSample).ToListAsync();
            var map = new Dictionary<string, int>();
            foreach (var u in all) foreach (var r in await um.GetRolesAsync(u)) map[r] = map.GetValueOrDefault(r) + 1;
            return (all, map);
        });
        Assert.True(users.Count >= 50);
        Assert.All(users, u => Assert.Null(u.PasswordHash));
        Assert.All(users, u => Assert.EndsWith(SampleAccounts.Domain, u.Email));
        Assert.All(users, u => Assert.False(u.LockoutEnabled));
        Assert.True(roles[Roles.Admin] >= 2 && roles[Roles.Operator] >= 3 && roles[Roles.Responder] >= 10 && roles[Roles.Citizen] >= 30);

        var c = factory.NewClient();
        var res = await AppFactory.PostAsync(c, "/api/v1/auth/login", new { email = SampleAccounts.OperatorEmail, password = "anything-at-all-1", remember = false });
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task History_spans_two_months_has_every_working_state_and_ratings()
    {
        var (oldest, newest, statuses, ratings) = await WithDbAsync(async (db, _) => (
            await db.Incidents.MinAsync(i => i.CreatedAtUtc), await db.Incidents.MaxAsync(i => i.CreatedAtUtc),
            await db.Incidents.Select(i => i.Status).Distinct().ToListAsync(), await db.Feedback.Select(f => f.Rating).ToListAsync()));
        Assert.True(DateTime.UtcNow - oldest > TimeSpan.FromDays(55));
        Assert.True(newest <= DateTime.UtcNow);
        Assert.Contains(IncidentStatus.Closed, statuses);
        Assert.Contains(IncidentStatus.Submitted, statuses);
        Assert.NotEmpty(ratings);
        Assert.All(ratings, r => Assert.InRange(r, 1, 5));
    }

    [Fact]
    public async Task Later_ticks_add_activity_without_duplicating_people_or_dating_into_the_future()
    {
        var (before, after, people, peopleAfter, maxStamp) = await WithDbAsync(async (db, um) =>
        {
            var gen = new ActivityGenerator(db, um);
            var a = await db.Incidents.CountAsync();
            var p = await db.Users.CountAsync();
            var later = DateTime.UtcNow.AddDays(2);
            await gen.TickAsync(later, false);
            var stamps = await db.Incidents.MaxAsync(i => i.CreatedAtUtc);
            return (a, await db.Incidents.CountAsync(), p, await db.Users.CountAsync(), (later - stamps).TotalMinutes);
        });
        Assert.True(after > before + 20);
        Assert.Equal(people, peopleAfter);
        Assert.InRange(maxStamp, 0, 120);
    }

    [Fact]
    public async Task Seeded_incident_descriptions_match_their_category()
    {
        var rows = await WithDbAsync((db, _) => db.Incidents.Where(i => i.Category == IncidentCategory.Fire).Select(i => i.Description).ToListAsync());
        Assert.NotEmpty(rows);
        Assert.All(rows, d => Assert.DoesNotContain("collision", d, StringComparison.OrdinalIgnoreCase));
    }
}
