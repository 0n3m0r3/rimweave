using RimWeave.Contributions;

namespace RimWeave.PresentationFallbacks;

/// <summary>A provider's declaration of a visual variant and its required resources.</summary>
/// <remarks>
/// Variant and resource keys are case-sensitive identifiers whose meaning is agreed by the caller and providers.
/// A fallback declaration applies directly to the named request. It does not create a chain of fallbacks.
/// </remarks>
public sealed class PresentationCandidate : IContribution
{
    /// <summary>The provider's contribution identity and optional attribution.</summary>
    /// <remarks>Providers may declare an exclusive responsibility before evaluation.</remarks>
    public ContributionMetadata Metadata { get; } = new();

    /// <summary>The request key for which this candidate is an exact match.</summary>
    public string Variant { get; }

    /// <summary>All resource keys that must be available for the candidate to be usable.</summary>
    public IReadOnlyList<string> RequiredResources { get; }

    /// <summary>Other request keys for which the provider offers this candidate as a fallback.</summary>
    public IReadOnlyList<string> FallbackFor { get; }

    /// <summary>Copies and validates a declaration, without discovering or loading resources.</summary>
    /// <param name="identity">The source's declared contribution identity.</param>
    /// <param name="variant">The exact request key.</param>
    /// <param name="requiredResources">The required resource keys. An empty sequence declares no requirements.</param>
    /// <param name="fallbackFor">The distinct request keys served as a fallback, or null for no fallback declaration.</param>
    /// <exception cref="ArgumentNullException">The identity or required resource sequence is null.</exception>
    /// <exception cref="ArgumentException">A key is invalid or the fallback targets include the exact request key.</exception>
    public PresentationCandidate(ContributionId identity, string variant, IEnumerable<string> requiredResources,
        IEnumerable<string>? fallbackFor = null)
    {
        Metadata.AssignIdentity(identity);
        Variant = IdentifierRules.ValidatePart(variant, nameof(variant));
        RequiredResources = SnapshotKeys(requiredResources, nameof(requiredResources));
        FallbackFor = fallbackFor is null ? Array.Empty<string>() : SnapshotKeys(fallbackFor, nameof(fallbackFor));
        if (FallbackFor.Contains(Variant))
            throw new ArgumentException("The exact variant cannot also be a fallback target.", nameof(fallbackFor));
    }

    private static IReadOnlyList<string> SnapshotKeys(IEnumerable<string> keys, string parameterName)
    {
        ArgumentNullException.ThrowIfNull(keys, parameterName);
        return Array.AsReadOnly(keys.Select(key => IdentifierRules.ValidatePart(key, parameterName))
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray());
    }
}
