using RimWeave.Contributions;

namespace RimWeave.Occurrences;

/// <summary>A kind of fact identified by a vocabulary namespace and a case-sensitive local name.</summary>
public sealed record FactType
{
    /// <summary>The vocabulary namespace, normalized to invariant lowercase.</summary>
    public string NamespaceId { get; }
    /// <summary>The case-sensitive fact name within that vocabulary.</summary>
    public string LocalId { get; }

    /// <summary>Declares or refers to a kind of fact using a namespace and a local name.</summary>
    /// <param name="namespaceId">A nonblank vocabulary namespace with no surrounding whitespace.</param>
    /// <param name="localId">A nonblank local name with no surrounding whitespace.</param>
    /// <exception cref="ArgumentException">An identifier is null, blank or has surrounding whitespace.</exception>
    public FactType(string namespaceId, string localId)
    {
        NamespaceId = IdentifierRules.NormalizeNamespace(namespaceId, nameof(namespaceId));
        LocalId = IdentifierRules.ValidatePart(localId, nameof(localId));
    }
}
