using RimWeave.Contributions;

namespace RimWeave.Locks;

/// <summary>An extensible release-means type identified by a namespace and a case-sensitive local key.</summary>
/// <remarks>
/// Any provider can define a means type without central registration or a framework update.
/// The namespace identifies the means vocabulary, not the lock owner or actor.
/// A means type establishes no universal key, permission or resource-consumption rule.
/// </remarks>
public sealed record LockReleaseMeansType
{
    /// <summary>The vocabulary namespace, normalized to invariant lowercase.</summary>
    public string NamespaceId { get; }

    /// <summary>The case-sensitive means name within that vocabulary.</summary>
    public string LocalId { get; }

    /// <summary>Defines or refers to a release-means type without a central registration step.</summary>
    /// <param name="namespaceId">A nonblank vocabulary namespace with no surrounding whitespace.</param>
    /// <param name="localId">A nonblank local name with no surrounding whitespace.</param>
    /// <exception cref="ArgumentException">An identifier is null, blank or has surrounding whitespace.</exception>
    public LockReleaseMeansType(string namespaceId, string localId)
    {
        NamespaceId = IdentifierRules.NormalizeNamespace(namespaceId, nameof(namespaceId));
        LocalId = IdentifierRules.ValidatePart(localId, nameof(localId));
    }
}
