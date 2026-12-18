using EmergencySupport.Core;

namespace EmergencySupport.Tests;

public class StateMachineTests
{
    [Theory]
    [InlineData(IncidentStatus.Submitted, IncidentStatus.Triaged)]
    [InlineData(IncidentStatus.Triaged, IncidentStatus.Dispatched)]
    [InlineData(IncidentStatus.Dispatched, IncidentStatus.EnRoute)]
    [InlineData(IncidentStatus.EnRoute, IncidentStatus.OnScene)]
    [InlineData(IncidentStatus.Submitted, IncidentStatus.Rejected)]
    [InlineData(IncidentStatus.Dispatched, IncidentStatus.Triaged)]
    public void Allows_valid_transitions(IncidentStatus from, IncidentStatus to) =>
        Assert.True(IncidentStateMachine.CanTransition(from, to));

    [Theory]
    [InlineData(IncidentStatus.Submitted, IncidentStatus.Resolved)]
    [InlineData(IncidentStatus.Submitted, IncidentStatus.Dispatched)]
    [InlineData(IncidentStatus.Triaged, IncidentStatus.OnScene)]
    [InlineData(IncidentStatus.Closed, IncidentStatus.Submitted)]
    [InlineData(IncidentStatus.Rejected, IncidentStatus.Triaged)]
    [InlineData(IncidentStatus.Cancelled, IncidentStatus.Dispatched)]
    public void Rejects_impossible_transitions(IncidentStatus from, IncidentStatus to) =>
        Assert.False(IncidentStateMachine.CanTransition(from, to));

    [Fact]
    public void Every_status_is_either_open_or_finished()
    {
        foreach (var s in Enum.GetValues<IncidentStatus>())
            Assert.NotEqual(IncidentStateMachine.IsOpen(s), IncidentStateMachine.IsFinished(s));
    }

    [Fact]
    public void Finished_statuses_have_no_next_states()
    {
        foreach (var s in new[] { IncidentStatus.Closed, IncidentStatus.Rejected, IncidentStatus.Cancelled })
            Assert.Empty(IncidentStateMachine.NextStates(s));
    }

    [Fact]
    public void Reporter_cannot_cancel_once_a_responder_is_on_the_way()
    {
        Assert.True(IncidentStateMachine.ReporterCanCancel(IncidentStatus.Submitted));
        Assert.False(IncidentStateMachine.ReporterCanCancel(IncidentStatus.EnRoute));
        Assert.False(IncidentStateMachine.ReporterCanCancel(IncidentStatus.Resolved));
    }
}

public class PriorityAdvisorTests
{
    [Fact]
    public void Immediate_danger_is_never_below_high()
    {
        foreach (var c in Enum.GetValues<IncidentCategory>())
            Assert.True(PriorityAdvisor.Suggest(c, true) >= IncidentPriority.High, c.ToString());
    }

    [Fact]
    public void Higher_priority_has_a_shorter_review_target()
    {
        Assert.True(PriorityAdvisor.AcknowledgeTarget(IncidentPriority.Critical) < PriorityAdvisor.AcknowledgeTarget(IncidentPriority.Low));
    }
}

public class GeoTests
{
    [Fact]
    public void Distance_between_known_points_is_close_to_reality()
    {

        var km = Geo.DistanceKm(23.7461, 90.3742, 23.7330, 90.4172);
        Assert.InRange(km, 3.5, 5.5);
    }

    [Fact] public void Distance_to_self_is_zero() => Assert.Equal(0, Geo.DistanceKm(23.7, 90.4, 23.7, 90.4), 6);

    [Theory]
    [InlineData(23.7, 90.4, true)]
    [InlineData(91.0, 0.0, false)]
    [InlineData(0.0, 181.0, false)]
    [InlineData(null, 90.0, false)]
    public void Validates_coordinates(double? lat, double? lon, bool expected) => Assert.Equal(expected, Geo.IsValid(lat, lon));
}

public class MedianAndReferenceTests
{
    [Fact] public void Median_of_nothing_is_null() => Assert.Null(Median.Of([]));

    [Fact]
    public void Median_of_odd_and_even_sets()
    {
        Assert.Equal(TimeSpan.FromMinutes(3), Median.Of([TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(3), TimeSpan.FromMinutes(100)]));
        Assert.Equal(TimeSpan.FromMinutes(2.5), Median.Of([TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(3), TimeSpan.FromMinutes(4)]));
    }

    [Fact]
    public void Reference_codes_follow_the_documented_format()
    {
        var code = ReferenceCodes.New(new DateTime(2026, 12, 18, 0, 0, 0, DateTimeKind.Utc), new Random(1));
        Assert.Matches(@"^ESS-261218-[A-Z0-9]{4}$", code);
    }
}
