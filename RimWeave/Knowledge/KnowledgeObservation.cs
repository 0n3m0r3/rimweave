using RimWeave.Contributions;

namespace RimWeave.Knowledge;

/// <summary>One contribution describing what a particular observer learned about a fact.</summary>
/// <remarks>
/// The fact identity is an opaque reference. Metadata identifies the report's contributor and may
/// describe its source using <see cref="ContributionMetadata.Origin"/>. The observer is identified
/// separately by <see cref="ObserverId"/>.
/// </remarks>
public sealed class KnowledgeObservation : IContribution
{
    /// <summary>The fact the report concerns.</summary>
    public ContributionId FactId { get; }

    /// <summary>The caller-defined, case-sensitive observer identifier.</summary>
    public string ObserverId { get; }

    /// <summary>The contribution metadata, including any declared origin or load error.</summary>
    public ContributionMetadata Metadata { get; }

    /// <summary>A read-only snapshot of the explicitly reported fields.</summary>
    public IReadOnlyDictionary<string, string> Fields { get; }

    /// <summary>Describes a report without resolving the fact or recording a game event.</summary>
    /// <param name="factId">The fact identity.</param>
    /// <param name="observerId">A nonblank observer identifier with no surrounding whitespace.</param>
    /// <param name="metadata">The contribution metadata, which may be undeclared or unavailable.</param>
    /// <param name="fields">The reported keys and values, following the same rules as <see cref="KnowledgeFact.Fields"/>.
    /// An empty sequence reports awareness of the fact alone.</param>
    public KnowledgeObservation(ContributionId factId, string observerId, ContributionMetadata metadata,
        IEnumerable<KeyValuePair<string, string>> fields)
    {
        ArgumentNullException.ThrowIfNull(factId);
        ArgumentNullException.ThrowIfNull(metadata);

        FactId = factId;
        ObserverId = IdentifierRules.ValidatePart(observerId, nameof(observerId));
        Metadata = metadata;
        Fields = KnowledgeFields.Snapshot(fields);
    }
}
