using RimWeave.Contributions;

namespace RimWeave.History;

/// <summary>A value key for comparing emissions in a caller-selected history scope.</summary>
/// <remarks>
/// Equality compares the attributed fact, source reference and declared observer. Opaque references
/// are compared case-sensitively. Providers must keep the same key components on re-emission
/// and distinguish separate records in that scope. Equality says nothing about payload equality
/// or whether another provider described the same event. The consumer decides how to use the key.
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
