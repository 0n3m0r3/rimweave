using RimWeave.Contributions;

namespace RimWeave.History;

/// <summary>A supplied result of a fact, expressed in the provider's vocabulary.</summary>
public sealed record HistoryOutcome
{
    /// <summary>The case-sensitive outcome kind, such as one declared for interruption or completion.</summary>
    public string Kind { get; }

    /// <summary>An optional opaque reference to the specific result.</summary>
    public string? Reference { get; }

    /// <summary>Captures a declared outcome without interpreting its meaning.</summary>
    /// <param name="kind">A nonblank outcome kind with no surrounding whitespace.</param>
    /// <param name="reference">An optional nonblank reference with no surrounding whitespace.</param>
    /// <exception cref="ArgumentNullException"><paramref name="kind"/> is null.</exception>
    /// <exception cref="ArgumentException">A supplied kind or reference is blank or has surrounding whitespace.</exception>
    public HistoryOutcome(string kind, string? reference = null)
    {
        Kind = IdentifierRules.ValidatePart(kind, nameof(kind));
        Reference = reference is null ? null : IdentifierRules.ValidatePart(reference, nameof(reference));
    }
}
