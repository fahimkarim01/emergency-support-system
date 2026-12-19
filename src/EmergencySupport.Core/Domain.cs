namespace EmergencySupport.Core;

public static class IncidentStateMachine
{
    private static readonly Dictionary<IncidentStatus, IncidentStatus[]> Allowed = new()
    {
        [IncidentStatus.Submitted] = [IncidentStatus.Triaged, IncidentStatus.Rejected, IncidentStatus.Cancelled],
        [IncidentStatus.Triaged] = [IncidentStatus.Dispatched, IncidentStatus.Rejected, IncidentStatus.Cancelled],

        [IncidentStatus.Dispatched] = [IncidentStatus.EnRoute, IncidentStatus.Triaged],
        [IncidentStatus.EnRoute] = [IncidentStatus.OnScene, IncidentStatus.Triaged],
        [IncidentStatus.OnScene] = [IncidentStatus.Resolved],
        [IncidentStatus.Resolved] = [IncidentStatus.Closed],
        [IncidentStatus.Closed] = [],
        [IncidentStatus.Rejected] = [],
        [IncidentStatus.Cancelled] = [],
    };

    public static bool CanTransition(IncidentStatus from, IncidentStatus to) =>
        Allowed.TryGetValue(from, out var targets) && targets.Contains(to);

    public static IReadOnlyList<IncidentStatus> NextStates(IncidentStatus from) =>
        Allowed.TryGetValue(from, out var targets) ? targets : [];

    public static bool IsOpen(IncidentStatus s) =>
        s is IncidentStatus.Submitted or IncidentStatus.Triaged or IncidentStatus.Dispatched
            or IncidentStatus.EnRoute or IncidentStatus.OnScene;

    public static bool ReporterCanCancel(IncidentStatus s) =>
        s is IncidentStatus.Submitted or IncidentStatus.Triaged;

    public static bool IsFinished(IncidentStatus s) => !IsOpen(s);

    public static int TrackerStep(IncidentStatus s) => s switch
    {
        IncidentStatus.Submitted => 0,
        IncidentStatus.Triaged => 1,
        IncidentStatus.Dispatched => 2,
        IncidentStatus.EnRoute => 2,
        IncidentStatus.OnScene => 3,
        IncidentStatus.Resolved => 4,
        IncidentStatus.Closed => 4,
        _ => -1
    };
}

public static class PriorityAdvisor
{

    public static IncidentPriority Suggest(IncidentCategory category, bool inImmediateDanger)
    {
        var lifeThreatening = category is IncidentCategory.Medical or IncidentCategory.Fire or IncidentCategory.Disaster or IncidentCategory.WaterRescue or IncidentCategory.WomenChildSafety;
        if (inImmediateDanger)
            return lifeThreatening ? IncidentPriority.Critical : IncidentPriority.High;

        return category switch
        {
            IncidentCategory.Fire or IncidentCategory.Disaster or IncidentCategory.WaterRescue or IncidentCategory.WomenChildSafety => IncidentPriority.High,
            IncidentCategory.Medical or IncidentCategory.Police or IncidentCategory.Accident or IncidentCategory.MissingPerson => IncidentPriority.Medium,
            _ => IncidentPriority.Low
        };
    }

    public static TimeSpan AcknowledgeTarget(IncidentPriority p) => p switch
    {
        IncidentPriority.Critical => TimeSpan.FromMinutes(2),
        IncidentPriority.High => TimeSpan.FromMinutes(5),
        IncidentPriority.Medium => TimeSpan.FromMinutes(15),
        _ => TimeSpan.FromMinutes(30)
    };
}

public static class Geo
{
    private const double EarthRadiusKm = 6371.0088;

    public static double DistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        static double Rad(double d) => d * Math.PI / 180.0;
        var dLat = Rad(lat2 - lat1);
        var dLon = Rad(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(Rad(lat1)) * Math.Cos(Rad(lat2)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return 2 * EarthRadiusKm * Math.Asin(Math.Min(1, Math.Sqrt(a)));
    }

    public static bool IsValid(double? lat, double? lon) =>
        lat is >= -90 and <= 90 && lon is >= -180 and <= 180;
}

public static class ReferenceCodes
{

    private const string Alphabet = "ABCDEFGHJKMNPQRSTVWXYZ23456789";

    public static string New(DateTime utcNow, Random? rng = null)
    {
        rng ??= Random.Shared;
        Span<char> suffix = stackalloc char[4];
        for (var i = 0; i < suffix.Length; i++) suffix[i] = Alphabet[rng.Next(Alphabet.Length)];
        return $"ESS-{utcNow:yyMMdd}-{new string(suffix)}";
    }
}

public static class Median
{
    public static TimeSpan? Of(IEnumerable<TimeSpan> values)
    {
        var sorted = values.OrderBy(v => v).ToList();
        if (sorted.Count == 0) return null;
        var mid = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[mid] : TimeSpan.FromTicks((sorted[mid - 1].Ticks + sorted[mid].Ticks) / 2);
    }
}
