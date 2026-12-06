using RimWeave.Contributions;

namespace RimWeave.Preferences;

/// <summary>An open vocabulary key identifying the context in which a preference applies.</summary>
public sealed record PreferenceContextKey
{
    /// <summary>The vocabulary namespace, normalized to invariant lowercase.</summary>
    public string NamespaceId { get; }

    /// <summary>The case-sensitive context name within that vocabulary.</summary>
    public string LocalId { get; }

    /// <summary>Defines or refers to an application context in the given vocabulary.</summary>
    /// <exception cref="ArgumentException">An identifier is null, blank or has surrounding whitespace.</exception>
    public PreferenceContextKey(string namespaceId, string localId)
    {
        NamespaceId = IdentifierRules.NormalizeNamespace(namespaceId, nameof(namespaceId));
        LocalId = IdentifierRules.ValidatePart(localId, nameof(localId));
    }
}
