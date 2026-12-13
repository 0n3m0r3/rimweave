using RimWeave.Contributions;

namespace RimWeave.History;

/// <summary>Optional temporal and contextual data attached to a supplied fact.</summary>
public sealed record HistoryContext
{
    /// <summary>The provider-reported tick, or null when omitted.</summary>
    public long? Tick { get; }

    /// <summary>An opaque context reference, such as a location or activity identifier.</summary>
    public string? Reference { get; }

    /// <summary>Captures the provider's context without resolving it.</summary>
    /// <param name="tick">A nonnegative tick, or null when omitted.</param>
    /// <param name="reference">An optional nonblank reference with no surrounding whitespace.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="tick"/> is negative.</exception>
    /// <exception cref="ArgumentException">A supplied <paramref name="reference"/> is blank or has surrounding whitespace.</exception>
    public HistoryContext(long? tick, string? reference = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(tick.GetValueOrDefault(), nameof(tick));
        if (reference is not null)
            IdentifierRules.ValidatePart(reference, nameof(reference));

        Tick = tick;
        Reference = reference;
    }
}
