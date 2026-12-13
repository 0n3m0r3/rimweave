using RimWeave.Contributions;

namespace RimWeave.Observations;

/// <summary>Inspects observations from a scope explicitly selected by the caller.</summary>
public static class ObservationOperations
{
    /// <summary>Collects the reports with readable metadata and identifies any reports with unreadable metadata.</summary>
    /// <param name="candidates">The observations in the caller's selected scope.</param>
    /// <returns>A read-only snapshot of valid reports and invalid candidates.</returns>
    /// <exception cref="ArgumentNullException">The sequence is null.</exception>
    /// <exception cref="ArgumentException">The sequence contains a null observation.</exception>
    /// <remarks>
    /// A report can be valid with no attribution or provenance declared. Repeated references count once,
    /// and distinct reports remain separate, even when they have the same identity or disagree.
    /// Multiple valid reports yield <see cref="ContributionLookupStatus.Ambiguous"/> when all metadata
    /// is readable. Unreadable metadata yields <see cref="ContributionLookupStatus.InvalidMetadata"/>
    /// and the remaining valid reports are still available. No status determines what an observer perceived.
    /// Use the owning domain's mutation thread when reading contribution metadata.
    /// </remarks>
    public static ContributionLookupResult<Observation> Collect(IEnumerable<Observation> candidates)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        return ContributionResolver.ResolveWhere(
            candidates, static candidate => candidate.Metadata, static (_, _) => true);
    }
}
