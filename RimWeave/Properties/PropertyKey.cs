using RimWeave.Contributions;

namespace RimWeave.Properties;

/// <summary>An extensible declared property key identified by a namespace and a case-sensitive local key.</summary>
/// <remarks>
/// Any provider can define a property key without central registration or a framework update.
/// The namespace identifies the property vocabulary, not the provider or target owner.
/// Distinct keys keep dimensions, health status, appearance and capabilities separate.
/// </remarks>
public sealed record PropertyKey
{
    /// <summary>The vocabulary namespace, normalized to invariant lowercase.</summary>
    public string NamespaceId { get; }

    /// <summary>The case-sensitive property name within that vocabulary.</summary>
    public string LocalId { get; }

    /// <summary>Defines or refers to a property key without a central registration step.</summary>
    /// <param name="namespaceId">A nonblank vocabulary namespace with no surrounding whitespace.</param>
    /// <param name="localId">A nonblank local name with no surrounding whitespace.</param>
    /// <exception cref="ArgumentException">An identifier is null, blank or has surrounding whitespace.</exception>
    public PropertyKey(string namespaceId, string localId)
    {
        NamespaceId = IdentifierRules.NormalizeNamespace(namespaceId, nameof(namespaceId));
        LocalId = IdentifierRules.ValidatePart(localId, nameof(localId));
    }
}
