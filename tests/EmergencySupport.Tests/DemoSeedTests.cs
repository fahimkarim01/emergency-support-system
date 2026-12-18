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
    public async Task The_seed_never_gives_a_responder_or_an_incident_two_active_assignments()
    {
        var (byResponder, byIncident) = await WithDbAsync(async (db, _) =>
        {
            var active = Assignment.ActiveStatuses;
            var rows = await db.Assignments.Where(a => active.Contains(a.Status)).Select(a => new { a.ResponderId, a.IncidentId }).ToListAsync();
            return (rows.GroupBy(r => r.ResponderId).Max(g => g.Count()), rows.GroupBy(r => r.IncidentId).Max(g => g.Count()));
        });
        Assert.Equal(1, byResponder);
        Assert.Equal(1, byIncident);
    }

    [Fact]
    public async Task Every_seeded_account_is_a_demo_account_that_cannot_be_locked_out()
    {
        var users = await WithDbAsync((db, _) => db.Users.ToListAsync());
        Assert.True(users.Count >= 20);
        Assert.All(users, u => Assert.EndsWith(DemoData.DemoDomain, u.Email));
        Assert.All(users, u => Assert.False(u.LockoutEnabled));
    }

    [Fact]
    public async Task The_seed_contains_live_incidents_in_every_working_state_and_rated_history()
    {
        var statuses = await WithDbAsync((db, _) => db.Incidents.Select(i => i.Status).Distinct().ToListAsync());
        foreach (var s in new[] { IncidentStatus.Submitted, IncidentStatus.Triaged, IncidentStatus.Dispatched, IncidentStatus.EnRoute, IncidentStatus.OnScene, IncidentStatus.Resolved, IncidentStatus.Closed })
            Assert.Contains(s, statuses);
        var ratings = await WithDbAsync((db, _) => db.Feedback.Select(f => f.Rating).ToListAsync());
        Assert.NotEmpty(ratings);
        Assert.All(ratings, r => Assert.InRange(r, 1, 5));
    }

    [Fact]
    public async Task Resetting_twice_gives_the_same_shape_and_does_not_duplicate_people()
    {
        var (first, second, people) = await WithDbAsync(async (db, users) =>
        {
            await DemoData.ResetAsync(db, users);
            var a = await db.Incidents.CountAsync();
            await DemoData.ResetAsync(db, users);
            var b = await db.Incidents.CountAsync();
            return (a, b, await db.Users.CountAsync());
        });
        Assert.Equal(first, second);
        Assert.InRange(people, 20, 40);
    }

    [Fact]
    public async Task Seeded_incident_descriptions_match_their_category()
    {
        var rows = await WithDbAsync((db, _) => db.Incidents.Where(i => i.Category == IncidentCategory.Fire).Select(i => i.Description).ToListAsync());
        Assert.NotEmpty(rows);
        Assert.All(rows, d => Assert.DoesNotContain("collision", d, StringComparison.OrdinalIgnoreCase));
    }
}
