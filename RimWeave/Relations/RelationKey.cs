using RimWeave.Contributions;

namespace RimWeave.Relations;

/// <summary>An extension-defined relation kind identified by a vocabulary namespace and local key.</summary>
public sealed record RelationKey
{
    /// <summary>The vocabulary namespace, normalized to invariant lowercase.</summary>
    public string NamespaceId { get; }

    /// <summary>The case-sensitive relation name within that vocabulary.</summary>
    public string LocalId { get; }

    /// <summary>Defines or refers to a relation kind without registration.</summary>
    /// <param name="namespaceId">A nonblank vocabulary namespace with no surrounding whitespace.</param>
    /// <param name="localId">A nonblank local name with no surrounding whitespace.</param>
    public RelationKey(string namespaceId, string localId)
    {
        NamespaceId = IdentifierRules.NormalizeNamespace(namespaceId, nameof(namespaceId));
        LocalId = IdentifierRules.ValidatePart(localId, nameof(localId));
    }
}
