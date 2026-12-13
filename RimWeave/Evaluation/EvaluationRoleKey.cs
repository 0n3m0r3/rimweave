using RimWeave.Contributions;

namespace RimWeave.Evaluation;

/// <summary>An open vocabulary key for the role a candidate is being evaluated for.</summary>
public sealed record EvaluationRoleKey
{
    /// <summary>The vocabulary namespace, normalized to invariant lowercase.</summary>
    public string NamespaceId { get; }

    /// <summary>The case-sensitive role name within the vocabulary.</summary>
    public string LocalId { get; }

    /// <summary>Defines or refers to a role without central registration.</summary>
    /// <param name="namespaceId">A nonblank namespace with no surrounding whitespace.</param>
    /// <param name="localId">A nonblank local name with no surrounding whitespace.</param>
    /// <exception cref="ArgumentException">An identifier is null, blank or has surrounding whitespace.</exception>
    public EvaluationRoleKey(string namespaceId, string localId)
    {
        NamespaceId = IdentifierRules.NormalizeNamespace(namespaceId, nameof(namespaceId));
        LocalId = IdentifierRules.ValidatePart(localId, nameof(localId));
    }
}
