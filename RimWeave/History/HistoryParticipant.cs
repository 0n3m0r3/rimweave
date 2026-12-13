using RimWeave.Contributions;

namespace RimWeave.History;

/// <summary>A supplied participant reference paired with its provider-defined role.</summary>
public sealed record HistoryParticipant
{
    /// <summary>The case-sensitive role identifier within the provider's vocabulary.</summary>
    public string Role { get; }

    /// <summary>The opaque participant reference, retained even if its target becomes unavailable.</summary>
    public string Reference { get; }

    /// <summary>Captures a role and reference without looking up the participant.</summary>
    /// <param name="role">A nonblank role identifier with no surrounding whitespace.</param>
    /// <param name="reference">A nonblank reference with no surrounding whitespace.</param>
    /// <exception cref="ArgumentNullException"><paramref name="role"/> or <paramref name="reference"/> is null.</exception>
    /// <exception cref="ArgumentException">A supplied role or reference is blank or has surrounding whitespace.</exception>
    public HistoryParticipant(string role, string reference)
    {
        Role = IdentifierRules.ValidatePart(role, nameof(role));
        Reference = IdentifierRules.ValidatePart(reference, nameof(reference));
    }
}
