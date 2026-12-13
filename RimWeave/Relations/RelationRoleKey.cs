using RimWeave.Contributions;

namespace RimWeave.Relations;

/// <summary>An extension-defined role that describes one endpoint of a relation.</summary>
public sealed record RelationRoleKey
{
    /// <summary>The vocabulary namespace, normalized to invariant lowercase.</summary>
    public string NamespaceId { get; }

    /// <summary>The case-sensitive role name within that vocabulary.</summary>
    public string LocalId { get; }

    /// <summary>Defines or refers to a role without registration.</summary>
    /// <param name="namespaceId">A nonblank vocabulary namespace with no surrounding whitespace.</param>
    /// <param name="localId">A nonblank local name with no surrounding whitespace.</param>
    public RelationRoleKey(string namespaceId, string localId)
    {
        NamespaceId = IdentifierRules.NormalizeNamespace(namespaceId, nameof(namespaceId));
        LocalId = IdentifierRules.ValidatePart(localId, nameof(localId));
    }
}
