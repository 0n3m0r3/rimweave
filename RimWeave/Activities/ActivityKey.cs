using RimWeave.Contributions;

namespace RimWeave.Activities;

/// <summary>An extensible activity key with a case-sensitive local identifier.</summary>
public sealed record ActivityKey
{
    /// <summary>The vocabulary namespace, normalized to invariant lowercase.</summary>
    public string NamespaceId { get; }

    /// <summary>The case-sensitive activity identifier within the namespace.</summary>
    public string LocalId { get; }

    /// <summary>Defines or refers to an activity key without registration.</summary>
    public ActivityKey(string namespaceId, string localId)
    {
        NamespaceId = IdentifierRules.NormalizeNamespace(namespaceId, nameof(namespaceId));
        LocalId = IdentifierRules.ValidatePart(localId, nameof(localId));
    }
}
