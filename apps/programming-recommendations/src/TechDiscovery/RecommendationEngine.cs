namespace TechDiscovery;

/// <summary>Transparent ranking. Scores are affinities, not calibrated success probabilities.</summary>
public sealed class RecommendationEngine
{
    public RecommendationResponse Recommend(RecommendationRequest request)
    {
        Validate(request);
        var profileIndex = Array.FindIndex(ResourceCatalog.Profiles, profile => profile.Id == request.ProfileId);
        var preferences = request.PreferenceMatrix[profileIndex].ToArray();
        var excluded = request.ExcludedResourceIds.ToHashSet(StringComparer.Ordinal);
        var effective = request.ColdStart ? "popularity" : request.Algorithm;
        var candidates = ResourceCatalog.Resources.Where(resource => !excluded.Contains(resource.Id)).ToArray();
        var ranked = candidates.Select(resource =>
        {
            var weightSum = resource.Weights.Sum();
            var contributions = ResourceCatalog.Categories.Select((category, i) =>
                new Contribution(category.Id, resource.Weights[i], preferences[i], preferences[i] * resource.Weights[i] / weightSum)).ToArray();
            // Divide once after the exact weighted sum. This preserves equal-score ties
            // independently of which category positions carry the same weights.
            var preferenceScore = resource.Weights.Select((weight, index) => weight * preferences[index]).Sum() / weightSum;
            var contentScore = (preferenceScore - 1) / 4;
            var popularity = (resource.PositiveVotes + ResourceCatalog.PriorWeight * ResourceCatalog.GlobalPrior)
                / (resource.TotalVotes + ResourceCatalog.PriorWeight);
            var score = effective switch
            {
                "content" => contentScore,
                "popularity" => popularity,
                _ => (1 - request.Alpha) * contentScore + request.Alpha * popularity
            };
            return new RankedRecommendation(resource.Id, 0, score, contentScore, preferenceScore, popularity, contributions);
        }).OrderByDescending(result => result.Score).ThenBy(result => result.ResourceId, StringComparer.Ordinal)
            .Take(request.TopN).Select((result, index) => result with { Rank = index + 1 }).ToArray();
        return new RecommendationResponse(request.Algorithm, effective, request.ProfileId, request.Alpha,
            ResourceCatalog.GlobalPrior, ResourceCatalog.PriorWeight, preferences, ranked, candidates.Length);
    }

    public static void Validate(RecommendationRequest request)
    {
        if (request.ProfileId is null || !ResourceCatalog.Profiles.Any(profile => profile.Id == request.ProfileId))
            throw new ArgumentException("profileId must identify a configured profile.");
        if (request.Algorithm is not ("content" or "popularity" or "hybrid"))
            throw new ArgumentException("algorithm must be content, popularity or hybrid.");
        if (!double.IsFinite(request.Alpha) || request.Alpha is < 0 or > 1)
            throw new ArgumentException("alpha must be a finite number between 0 and 1.");
        if (request.TopN < 1 || request.TopN > ResourceCatalog.Resources.Length)
            throw new ArgumentException($"topN must be an integer from 1 to {ResourceCatalog.Resources.Length}.");
        if (request.PreferenceMatrix is null || request.PreferenceMatrix.Length != ResourceCatalog.Profiles.Length
            || request.PreferenceMatrix.Any(row => row is null || row.Length != ResourceCatalog.Categories.Length
                || row.Any(value => value is < 1 or > 5)))
            throw new ArgumentException($"preferenceMatrix must contain {ResourceCatalog.Profiles.Length} rows of {ResourceCatalog.Categories.Length} integer preferences from 1 to 5.");
        if (request.ExcludedResourceIds is null || request.ExcludedResourceIds.Length > ResourceCatalog.Resources.Length
            || request.ExcludedResourceIds.Any(id => id is null || !ResourceCatalog.Resources.Any(resource => resource.Id == id))
            || request.ExcludedResourceIds.Distinct(StringComparer.Ordinal).Count() != request.ExcludedResourceIds.Length)
            throw new ArgumentException("excludedResourceIds must be a unique list of configured resource identifiers.");
    }
}
