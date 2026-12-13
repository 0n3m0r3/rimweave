using RimWeave.Contributions;

namespace RimWeave.PresentationFallbacks;

/// <summary>Passively evaluates declarations in a caller-supplied scope.</summary>
public static class PresentationFallbackEvaluator
{
    /// <summary>Reports exact matches, declared fallbacks, unavailable resources and competing declarations.</summary>
    /// <param name="requestedVariant">The case-sensitive variant key requested by the extension.</param>
    /// <param name="candidates">The candidates currently present in the caller's scope.</param>
    /// <param name="availability">The caller's snapshot of available resource keys.</param>
    /// <returns>A snapshot ordered for diagnostics, with every usable exact match or, failing that, every usable fallback.</returns>
    /// <exception cref="ArgumentNullException">The request key, sequence or availability is null.</exception>
    /// <exception cref="ArgumentException">The request key is invalid or the sequence contains a null candidate.</exception>
    /// <remarks>
    /// Repeated references to the same declaration count once. Distinct declarations remain separate even with equal attribution.
    /// Supply a stable candidate sequence and metadata for each call. Reevaluation uses only the newly supplied inputs.
    /// </remarks>
    public static PresentationEvaluation Evaluate(string requestedVariant, IEnumerable<PresentationCandidate> candidates,
        PresentationAvailability availability)
    {
        IdentifierRules.ValidatePart(requestedVariant, nameof(requestedVariant));
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(availability);

        var evaluations = new List<PresentationCandidateEvaluation>();
        foreach (var candidate in candidates.Distinct<PresentationCandidate>(ReferenceEqualityComparer.Instance))
        {
            if (candidate is null)
                throw new ArgumentException("Candidates must not contain null declarations.", nameof(candidates));

            var match = candidate.Variant == requestedVariant ? PresentationMatch.Exact
                : candidate.FallbackFor.Contains(requestedVariant) ? PresentationMatch.DeclaredFallback
                : PresentationMatch.None;
            evaluations.Add(new PresentationCandidateEvaluation(candidate, match, availability));
        }

        return new PresentationEvaluation(evaluations
            .OrderBy(candidate => candidate.Identity.OwnerId, StringComparer.Ordinal)
            .ThenBy(candidate => candidate.Identity.LocalId, StringComparer.Ordinal)
            .ThenBy(candidate => candidate.Variant, StringComparer.Ordinal)
            .ThenBy(candidate => candidate.DeclaredMatch)
            .ThenBy(candidate => candidate.ExclusiveResponsibility, StringComparer.Ordinal)
            .ThenBy(candidate => candidate.MissingResources, Comparer<IReadOnlyList<string>>.Create(CompareKeys))
            .ToArray());
    }

    private static int CompareKeys(IReadOnlyList<string> left, IReadOnlyList<string> right)
    {
        var sharedLength = Math.Min(left.Count, right.Count);
        for (var index = 0; index < sharedLength; index++)
        {
            var comparison = StringComparer.Ordinal.Compare(left[index], right[index]);
            if (comparison != 0)
                return comparison;
        }

        return left.Count.CompareTo(right.Count);
    }
}
