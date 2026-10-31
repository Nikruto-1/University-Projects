using System.Text.Json.Serialization;

namespace TechDiscovery;

public sealed record LocalizedText(string En, string Uk);
public sealed record Category(string Id, LocalizedText Name);
public sealed record UserProfile(string Id, LocalizedText Name, LocalizedText Description);
public sealed record TechResource(string Id, LocalizedText Title, LocalizedText Description,
    double[] Weights, int PositiveVotes, int TotalVotes, string? TrackId = null);

public sealed class RecommendationRequest
{
    public required string ProfileId { get; init; }
    public required int[][] PreferenceMatrix { get; init; }
    public required string Algorithm { get; init; }
    public required double Alpha { get; init; }
    public required int TopN { get; init; }
    public required bool ColdStart { get; init; }
    public required string[] ExcludedResourceIds { get; init; }
}

public sealed record Contribution(string CategoryId, double Weight, int Preference,
    [property: JsonPropertyName("contribution")] double ContributionValue);
public sealed record RankedRecommendation(string ResourceId, int Rank, double Score, double ContentScore,
    double PreferenceScore, double PopularityScore, Contribution[] Contributions);
public sealed record RecommendationResponse(string Algorithm, string EffectiveAlgorithm, string ProfileId,
    double Alpha, double GlobalPrior, double PriorWeight, int[] Preferences,
    RankedRecommendation[] Results, int CandidateCount);

public sealed record RoadmapNode(string Id, string? TrackId, LocalizedText Title,
    LocalizedText Description, string[] PrerequisiteIds, string Url, string Kind);
public sealed record RoadmapTrack(string Id, LocalizedText Title, LocalizedText Description, string[] NodeIds);
public sealed class RoadmapRequest
{
    public required string TrackId { get; init; }
    public required string[] CompletedNodeIds { get; init; }
}
public sealed record RoadmapNodeState(string Id, string Status, string[] UnmetPrerequisiteIds);
public sealed record RoadmapResponse(string TrackId, int CompletedCount, int TotalCount,
    double Progress, RoadmapNodeState[] OrderedNodes, string? NextNodeId);
