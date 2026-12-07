using RimWeave.Contributions;

namespace RimWeave.Evaluation;

/// <summary>An open vocabulary key for the kind of context supplied to an evaluator.</summary>
public sealed record EvaluationContextKey
{
    /// <summary>The vocabulary namespace, normalized to invariant lowercase.</summary>
    public string NamespaceId { get; }

    /// <summary>The case-sensitive context name within the vocabulary.</summary>
    public string LocalId { get; }

    /// <summary>Defines or refers to a context without central registration.</summary>
    /// <param name="namespaceId">A nonblank namespace with no surrounding whitespace.</param>
    /// <param name="localId">A nonblank local name with no surrounding whitespace.</param>
    /// <exception cref="ArgumentException">An identifier is null, blank or has surrounding whitespace.</exception>
    public EvaluationContextKey(string namespaceId, string localId)
    {
        NamespaceId = IdentifierRules.NormalizeNamespace(namespaceId, nameof(namespaceId));
        LocalId = IdentifierRules.ValidatePart(localId, nameof(localId));
    }
}
