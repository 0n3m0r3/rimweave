using RimWeave.Contributions;

namespace RimWeave.Activities;

/// <summary>An extensible participant role key with a case-sensitive local identifier.</summary>
public sealed record ActivityRoleKey
{
    /// <summary>The vocabulary namespace, normalized to invariant lowercase.</summary>
    public string NamespaceId { get; }

    /// <summary>The case-sensitive role identifier within the namespace.</summary>
    public string LocalId { get; }

    /// <summary>Defines or refers to a role key without registration.</summary>
    public ActivityRoleKey(string namespaceId, string localId)
    {
        NamespaceId = IdentifierRules.NormalizeNamespace(namespaceId, nameof(namespaceId));
        LocalId = IdentifierRules.ValidatePart(localId, nameof(localId));
    }
}
