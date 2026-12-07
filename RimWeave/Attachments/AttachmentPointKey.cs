using RimWeave.Contributions;

namespace RimWeave.Attachments;

/// <summary>An extensible key naming a declared connection point on a subject or support.</summary>
public sealed record AttachmentPointKey
{
    /// <summary>The vocabulary namespace, normalized to invariant lowercase.</summary>
    public string NamespaceId { get; }

    /// <summary>The case-sensitive point name within that vocabulary.</summary>
    public string LocalId { get; }

    /// <summary>Defines or refers to a connection point key.</summary>
    /// <param name="namespaceId">A nonblank vocabulary namespace with no surrounding whitespace.</param>
    /// <param name="localId">A nonblank local name with no surrounding whitespace.</param>
    /// <exception cref="ArgumentException">An identifier is null, blank or has surrounding whitespace.</exception>
    public AttachmentPointKey(string namespaceId, string localId)
    {
        NamespaceId = IdentifierRules.NormalizeNamespace(namespaceId, nameof(namespaceId));
        LocalId = IdentifierRules.ValidatePart(localId, nameof(localId));
    }
}
