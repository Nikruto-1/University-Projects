namespace TechDiscovery;

/// <summary>Pure evaluation of an explicitly supplied progress snapshot. No server-side user state.</summary>
public sealed class RoadmapService
{
    public RoadmapResponse Evaluate(RoadmapRequest request)
    {
        var track = RoadmapCatalog.Tracks.FirstOrDefault(track => track.Id == request.TrackId)
            ?? throw new ArgumentException("trackId must identify a configured roadmap.");
        var nodes = RoadmapCatalog.Nodes.ToDictionary(node => node.Id, StringComparer.Ordinal);
        if (request.CompletedNodeIds is null || request.CompletedNodeIds.Length > nodes.Count
            || request.CompletedNodeIds.Any(id => id is null || !nodes.ContainsKey(id))
            || request.CompletedNodeIds.Distinct(StringComparer.Ordinal).Count() != request.CompletedNodeIds.Length)
            throw new ArgumentException("completedNodeIds must be a unique list of known roadmap nodes.");
        var completed = request.CompletedNodeIds.ToHashSet(StringComparer.Ordinal);
        if (completed.Any(id => nodes[id].PrerequisiteIds.Any(prerequisite => !completed.Contains(prerequisite))))
            throw new ArgumentException("Completed nodes must include their prerequisites.");
        var route = RoadmapCatalog.FoundationIds.Concat(track.NodeIds).ToArray();
        var states = route.Select(id =>
        {
            var unmet = nodes[id].PrerequisiteIds.Where(prerequisite => !completed.Contains(prerequisite)).ToArray();
            return new RoadmapNodeState(id, completed.Contains(id) ? "completed" : unmet.Length == 0 ? "available" : "locked", unmet);
        }).ToArray();
        var completedCount = route.Count(completed.Contains);
        return new(track.Id, completedCount, route.Length, (double)completedCount / route.Length,
            states, states.FirstOrDefault(node => node.Status == "available")?.Id);
    }
}
