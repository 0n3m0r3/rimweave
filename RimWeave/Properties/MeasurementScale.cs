using RimWeave.Contributions;

namespace RimWeave.Properties;

/// <summary>An extensible measurement scale or unit identified by a namespace and a case-sensitive local key.</summary>
/// <remarks>
/// Any provider can define a scale without central registration or a framework update.
/// The namespace identifies the scale vocabulary, not the provider or target owner.
/// RimWeave defines no closed unit catalog and performs no automatic conversion between scales.
/// </remarks>
public sealed record MeasurementScale
{
    /// <summary>The vocabulary namespace, normalized to invariant lowercase.</summary>
    public string NamespaceId { get; }

    /// <summary>The case-sensitive scale or unit name within that vocabulary.</summary>
    public string LocalId { get; }

    /// <summary>Defines or refers to a measurement scale without a central registration step.</summary>
    /// <param name="namespaceId">A nonblank vocabulary namespace with no surrounding whitespace.</param>
    /// <param name="localId">A nonblank local name with no surrounding whitespace.</param>
    /// <exception cref="ArgumentException">An identifier is null, blank or has surrounding whitespace.</exception>
    public MeasurementScale(string namespaceId, string localId)
    {
        NamespaceId = IdentifierRules.NormalizeNamespace(namespaceId, nameof(namespaceId));
        LocalId = IdentifierRules.ValidatePart(localId, nameof(localId));
    }
}
