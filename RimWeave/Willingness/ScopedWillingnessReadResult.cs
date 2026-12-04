using RimWeave.Contributions;

namespace RimWeave.Willingness;

/// <summary>A passive lookup and per-source outcomes in a caller-supplied scope.</summary>
/// <typeparam name="TSource">The contribution type retained in the scope.</typeparam>
/// <typeparam name="TParticipant">The reference type representing the subject and participants.</typeparam>
public sealed class ScopedWillingnessReadResult<TSource, TParticipant>
    where TSource : class, IWillingnessContribution<TParticipant>
    where TParticipant : class
{
    /// <summary>The scoped lookup, including every distinct contribution and any invalid candidates.</summary>
    public ContributionLookupResult<TSource> Lookup { get; }

    /// <summary>One outcome per valid match in lookup order. An invalid or empty scope has no readings.</summary>
    public IReadOnlyList<WillingnessReadResult<TParticipant>> Readings { get; }

    internal ScopedWillingnessReadResult(
        ContributionLookupResult<TSource> lookup,
        IReadOnlyList<WillingnessReadResult<TParticipant>> readings)
    {
        Lookup = lookup;
        Readings = readings;
    }
}
