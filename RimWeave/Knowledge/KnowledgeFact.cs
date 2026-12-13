using RimWeave.Contributions;

namespace RimWeave.Knowledge;

/// <summary>A fact identified by its provider, with the fields supplied by that provider.</summary>
/// <remarks>
/// Field keys and values are case-sensitive tokens whose meanings are agreed by consumers.
/// A fact does not establish that any observer knows it.
/// </remarks>
public sealed class KnowledgeFact
{
    /// <summary>The identity of this fact within the caller's scope.</summary>
    public ContributionId Id { get; }

    /// <summary>A read-only snapshot of the fact's declared fields.</summary>
    public IReadOnlyDictionary<string, string> Fields { get; }

    /// <summary>Describes a fact without registering or publishing it.</summary>
    /// <param name="id">The fact identity.</param>
    /// <param name="fields">Field pairs with unique keys. Keys and values are nonblank and have no surrounding whitespace.</param>
    /// <exception cref="ArgumentNullException"><paramref name="id"/>, <paramref name="fields"/> or a field key or value is null.</exception>
    /// <exception cref="ArgumentException">A field key or value is blank or has surrounding whitespace, or a key is duplicated.</exception>
    public KnowledgeFact(ContributionId id, IEnumerable<KeyValuePair<string, string>> fields)
    {
        ArgumentNullException.ThrowIfNull(id);

        Id = id;
        Fields = KnowledgeFields.Snapshot(fields);
    }
}
