using RimWeave.Contributions;

namespace RimWeave.Equipment;

/// <summary>An extensible key for a specific action or capability.</summary>
public sealed record EquipmentActionKey
{
    /// <summary>The vocabulary namespace, normalized to invariant lowercase.</summary>
    public string NamespaceId { get; }

    /// <summary>The case-sensitive name within the vocabulary.</summary>
    public string LocalId { get; }

    /// <summary>Defines or refers to an action or capability in a provider-declared vocabulary.</summary>
    /// <exception cref="ArgumentException">An identifier is null, blank or has surrounding whitespace.</exception>
    public EquipmentActionKey(string namespaceId, string localId)
    {
        NamespaceId = IdentifierRules.NormalizeNamespace(namespaceId, nameof(namespaceId));
        LocalId = IdentifierRules.ValidatePart(localId, nameof(localId));
    }
}
