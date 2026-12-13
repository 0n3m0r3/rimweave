using RimWeave.Contributions;

namespace RimWeave.History;

/// <summary>A value key for comparing emissions in a caller-selected history scope.</summary>
/// <remarks>
/// Equality uses the <see cref="ContributionId"/> value and compares the source and observer
/// references using ordinal, case-sensitive equality. An omitted observer forms its own
/// perspective. The origin type, context, participants and outcomes are outside the key.
/// Providers must reuse the key components on re-emission and distinguish separate records
/// in the same scope. Consumers decide what matching keys mean for their own storage.
/// </remarks>
public sealed record HistorySourceKey
{
    /// <summary>The attributed fact identifier, including the provider identifier.</summary>
    public ContributionId Fact { get; }

    /// <summary>The opaque reference supplied in the entry's origin.</summary>
    public string SourceReference { get; }

    /// <summary>The declared observer reference, if any.</summary>
    public string? ObserverReference { get; }

    internal HistorySourceKey(ContributionId fact, string sourceReference, string? observerReference)
    {
        Fact = fact;
        SourceReference = sourceReference;
        ObserverReference = observerReference;
    }
}
