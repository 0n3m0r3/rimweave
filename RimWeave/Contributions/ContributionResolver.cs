namespace RimWeave.Contributions;

/// <summary>Resolves contributions in a caller-supplied scope without keeping a registry.</summary>
/// <remarks>
/// The caller selects the authoritative collection and target scope. Candidates are enumerated
/// once per query. Each distinct instance is read and counted once, using reference identity rather
/// than provider equality. Distinct instances remain separate even when their metadata matches.
/// Their order never selects a winner. Use the owning domain's mutation thread.
/// </remarks>
public static class ContributionResolver
{
    /// <summary>Returns every candidate with the requested identity, without modifying storage.</summary>
    /// <typeparam name="T">The caller's contribution type.</typeparam>
    /// <param name="candidates">The authoritative candidates in a scope already selected by the caller.</param>
    /// <param name="identity">The attribution value to match.</param>
    /// <returns>A read-only snapshot reporting invalid metadata, no match, one match or multiple matches.</returns>
    /// <exception cref="ArgumentNullException">The sequence or identity is null.</exception>
    /// <exception cref="ArgumentException">The sequence contains a null candidate.</exception>
    /// <exception cref="InvalidOperationException">A candidate exposes null metadata.</exception>
    /// <remarks>Enumeration and provider exceptions propagate. A match does not reserve an instance.</remarks>
    public static ContributionLookupResult<T> Resolve<T>(
        IEnumerable<T> candidates, ContributionId identity) where T : class, IContribution =>
        Resolve(candidates, identity, static candidate => candidate.Metadata);

    // Native adapters bind authoritative metadata without dispatching a reimplemented interface.
    internal static ContributionLookupResult<T> Resolve<T>(IEnumerable<T> candidates,
        ContributionId identity, Func<T, ContributionMetadata> readMetadata) where T : class, IContribution
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(identity);

        return ResolveWhere(candidates, readMetadata, (_, metadata) => metadata.Identity == identity);
    }

    /// <summary>Finds explicit exclusive claimants without treating ordinary observers as owners.</summary>
    /// <typeparam name="T">The caller's contribution type.</typeparam>
    /// <param name="candidates">The authoritative candidates in one selected responsibility scope.</param>
    /// <param name="responsibility">The exact, case-sensitive key agreed by cooperating providers.</param>
    /// <returns>A snapshot reporting invalid metadata before considering the number of explicit claimants.</returns>
    /// <exception cref="ArgumentNullException">The candidate sequence is null.</exception>
    /// <exception cref="ArgumentException">The key is invalid or a candidate is null.</exception>
    /// <exception cref="InvalidOperationException">A candidate exposes null metadata.</exception>
    /// <remarks>This query neither discovers arbitrary effects nor infers their gameplay compatibility.</remarks>
    public static ContributionLookupResult<T> ResolveExclusiveClaim<T>(
        IEnumerable<T> candidates, string responsibility) where T : class, IContribution =>
        ResolveExclusiveClaim(candidates, responsibility, static candidate => candidate.Metadata);

    internal static ContributionLookupResult<T> ResolveExclusiveClaim<T>(IEnumerable<T> candidates,
        string responsibility, Func<T, ContributionMetadata> readMetadata) where T : class, IContribution
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ContributionMetadata.ValidateResponsibility(responsibility);

        return ResolveWhere(candidates, readMetadata, (_, metadata) => metadata.ExclusiveResponsibility == responsibility);
    }

    internal static ContributionLookupResult<T> ResolveWhere<T>(
        IEnumerable<T> candidates, Func<T, ContributionMetadata> readMetadata,
        Func<T, ContributionMetadata, bool> matchesQuery) where T : class, IContribution
    {
        var seen = new HashSet<T>(ReferenceEqualityComparer.Instance);
        var matches = new List<T>();
        var invalidCandidates = new List<T>();
        foreach (var candidate in candidates)
        {
            if (!seen.Add(candidate)) continue;
            var metadata = ReadMetadata(candidate, readMetadata);
            if (metadata.LoadError is not null)
                invalidCandidates.Add(candidate);
            else if (matchesQuery(candidate, metadata))
                matches.Add(candidate);
        }

        return new ContributionLookupResult<T>(matches, invalidCandidates);
    }

    private static ContributionMetadata ReadMetadata<T>(T candidate, Func<T, ContributionMetadata> readMetadata) where T : class, IContribution
    {
        if (candidate is null)
            throw new ArgumentException("Candidates must not contain null contributions.", nameof(candidate));

        return readMetadata(candidate)
            ?? throw new InvalidOperationException("A contribution must expose non-null metadata.");
    }
}
