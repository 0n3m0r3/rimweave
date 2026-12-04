using RimWeave.Contributions;

namespace RimWeave.Willingness;

/// <summary>An extensible role key identified by a namespace and a case-sensitive local key.</summary>
public sealed record WillingnessRoleKey
{
    /// <summary>The vocabulary namespace, normalized to invariant lowercase.</summary>
    public string NamespaceId { get; }

    /// <summary>The case-sensitive name within that vocabulary.</summary>
    public string LocalId { get; }

    /// <summary>Defines or refers to a role key.</summary>
    /// <param name="namespaceId">A nonblank vocabulary namespace with no surrounding whitespace.</param>
    /// <param name="localId">A nonblank local name with no surrounding whitespace.</param>
    /// <exception cref="ArgumentException">An identifier is null, blank or has surrounding whitespace.</exception>
    public WillingnessRoleKey(string namespaceId, string localId)
    {
        NamespaceId = IdentifierRules.NormalizeNamespace(namespaceId, nameof(namespaceId));
        LocalId = IdentifierRules.ValidatePart(localId, nameof(localId));
    }
}
