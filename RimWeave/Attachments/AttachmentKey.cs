using RimWeave.Contributions;

namespace RimWeave.Attachments;

/// <summary>An extensible key for a declared attachment or occupation.</summary>
public sealed record AttachmentKey
{
    /// <summary>The vocabulary namespace, normalized to invariant lowercase.</summary>
    public string NamespaceId { get; }

    /// <summary>The case-sensitive attachment name within that vocabulary.</summary>
    public string LocalId { get; }

    /// <summary>Defines or refers to an attachment key.</summary>
    /// <param name="namespaceId">A nonblank vocabulary namespace with no surrounding whitespace.</param>
    /// <param name="localId">A nonblank local name with no surrounding whitespace.</param>
    /// <exception cref="ArgumentException">An identifier is null, blank or has surrounding whitespace.</exception>
    public AttachmentKey(string namespaceId, string localId)
    {
        NamespaceId = IdentifierRules.NormalizeNamespace(namespaceId, nameof(namespaceId));
        LocalId = IdentifierRules.ValidatePart(localId, nameof(localId));
    }
}
