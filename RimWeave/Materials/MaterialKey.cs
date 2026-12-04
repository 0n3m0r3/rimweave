using RimWeave.Contributions;

namespace RimWeave.Materials;

/// <summary>An extensible material key with an invariant lowercase namespace and a case-sensitive local name.</summary>
/// <remarks>The key identifies vocabulary declared by cooperating providers. It carries no gameplay properties.</remarks>
public sealed record MaterialKey
{
    /// <summary>The vocabulary namespace, normalized to invariant lowercase.</summary>
    public string NamespaceId { get; }

    /// <summary>The case-sensitive material name within the vocabulary.</summary>
    public string LocalId { get; }

    /// <summary>Defines or refers to a material using two nonblank identifiers without surrounding whitespace.</summary>
    public MaterialKey(string namespaceId, string localId)
    {
        NamespaceId = IdentifierRules.NormalizeNamespace(namespaceId, nameof(namespaceId));
        LocalId = IdentifierRules.ValidatePart(localId, nameof(localId));
    }
}
