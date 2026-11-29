using RimWeave.Contributions;

namespace RimWeave.Willingness;

/// <summary>Passively reads attributed willingness decisions and checks their context.</summary>
public static class WillingnessOperations
{
    /// <summary>Observes one exact willingness contribution.</summary>
    /// <remarks>
    /// Invalid metadata takes precedence over missing identity. Both stop the read before the provider is consulted.
    /// A stale decision retains the provider's original context. Provider exceptions propagate.
    /// </remarks>
    /// <typeparam name="TParticipant">The reference type representing the subject and participants.</typeparam>
    /// <param name="source">The exact contribution to observe.</param>
    /// <param name="context">The context for which the caller requests a decision.</param>
    /// <returns>The read outcome, with an attributed decision only when the provider supplied one.</returns>
    /// <exception cref="ArgumentNullException">The source or context is null.</exception>
    /// <exception cref="InvalidOperationException">The source exposes null metadata or returns a null reading.</exception>
    public static WillingnessReadResult<TParticipant> Read<TParticipant>(
        IWillingnessContribution<TParticipant> source,
        WillingnessContext<TParticipant> context)
        where TParticipant : class
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(context);

        ContributionMetadata metadata = source.Metadata
            ?? throw new InvalidOperationException("A willingness contribution must expose non-null metadata.");
        if (metadata.LoadError is not null)
            return new WillingnessReadResult<TParticipant>(WillingnessReadStatus.InvalidMetadata, source, context);

        return ReadWithIdentity(source, context, metadata.Identity);
    }

    /// <summary>Observes every distinct contribution in an authoritative scope supplied by the caller.</summary>
    /// <remarks>
    /// The resolver enumerates the scope once and deduplicates by reference. Invalid metadata anywhere
    /// in the scope prevents all provider reads. When several contributions are present, including
    /// those with the same identity, each gets its own outcome. Missing identity blocks only that
    /// source's read. Use the owning domain's mutation thread to observe the scope.
    /// </remarks>
    /// <typeparam name="TSource">The contribution type retained in the scope.</typeparam>
    /// <typeparam name="TParticipant">The reference type representing the subject and participants.</typeparam>
    /// <param name="candidates">The authoritative contributions selected by the caller.</param>
    /// <param name="context">The context for which the caller requests decisions.</param>
    /// <returns>The lookup and the individual read outcomes for a scope with valid metadata.</returns>
    /// <exception cref="ArgumentNullException">The candidates sequence or context is null.</exception>
    /// <exception cref="ArgumentException">The candidates sequence contains a null source.</exception>
    /// <exception cref="InvalidOperationException">A candidate exposes null metadata or returns a null reading.</exception>
    public static ScopedWillingnessReadResult<TSource, TParticipant> Read<TSource, TParticipant>(
        IEnumerable<TSource> candidates,
        WillingnessContext<TParticipant> context)
        where TSource : class, IWillingnessContribution<TParticipant>
        where TParticipant : class
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(context);

        var identities = new Dictionary<TSource, ContributionId?>(ReferenceEqualityComparer.Instance);
        ContributionLookupResult<TSource> lookup = ContributionResolver.ResolveWhere(
            candidates,
            static candidate => candidate.Metadata,
            (candidate, metadata) =>
            {
                identities.Add(candidate, metadata.Identity);
                return true;
            });

        if (lookup.Status == ContributionLookupStatus.InvalidMetadata)
            return new ScopedWillingnessReadResult<TSource, TParticipant>(lookup, []);

        var readings = new WillingnessReadResult<TParticipant>[lookup.Matches.Count];
        for (int i = 0; i < readings.Length; i++)
        {
            TSource source = lookup.Matches[i];
            readings[i] = ReadWithIdentity(source, context, identities[source]);
        }

        return new ScopedWillingnessReadResult<TSource, TParticipant>(lookup, Array.AsReadOnly(readings));
    }

    private static WillingnessReadResult<TParticipant> ReadWithIdentity<TParticipant>(
        IWillingnessContribution<TParticipant> source,
        WillingnessContext<TParticipant> context,
        ContributionId? identity)
        where TParticipant : class
    {
        if (identity is null)
            return new WillingnessReadResult<TParticipant>(WillingnessReadStatus.MissingIdentity, source, context);

        WillingnessReading<TParticipant> reading = source.Read()
            ?? throw new InvalidOperationException("A willingness contribution must return a non-null reading.");

        if (reading.Status == WillingnessReadingStatus.ProviderUnavailable)
            return new WillingnessReadResult<TParticipant>(WillingnessReadStatus.ProviderUnavailable, source, context);

        if (reading.Status == WillingnessReadingStatus.SubjectUnavailable)
            return new WillingnessReadResult<TParticipant>(WillingnessReadStatus.SubjectUnavailable, source, context);

        WillingnessContext<TParticipant> observedContext = reading.Context
            ?? throw new InvalidOperationException("An available willingness reading must have a context.");
        var decision = new WillingnessDecision<TParticipant>(identity, observedContext, reading);
        WillingnessReadStatus status = observedContext.Matches(context)
            ? WillingnessReadStatus.Current
            : WillingnessReadStatus.StaleContext;

        return new WillingnessReadResult<TParticipant>(status, source, context, decision);
    }
}
