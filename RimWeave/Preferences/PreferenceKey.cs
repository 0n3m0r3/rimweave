using RimWeave.Contributions;

namespace RimWeave.Preferences;

/// <summary>An open vocabulary key identifying a preference independently of its provider.</summary>
public sealed record PreferenceKey
{
    /// <summary>The vocabulary namespace, normalized to invariant lowercase.</summary>
    public string NamespaceId { get; }

    /// <summary>The case-sensitive preference name within that vocabulary.</summary>
    public string LocalId { get; }

    /// <summary>Defines or refers to a preference in the given vocabulary.</summary>
    /// <exception cref="ArgumentException">An identifier is null, blank or has surrounding whitespace.</exception>
    public PreferenceKey(string namespaceId, string localId)
    {
        NamespaceId = IdentifierRules.NormalizeNamespace(namespaceId, nameof(namespaceId));
        LocalId = IdentifierRules.ValidatePart(localId, nameof(localId));
    }
}
