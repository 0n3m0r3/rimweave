using RimWeave.Contributions;

namespace RimWeave.Occurrences;

/// <summary>An immutable description of a fact with its available attribution and provenance.</summary>
/// <remarks>
/// A consumer can compare complete keys to recognize replays. Each consumer owns the set of
/// complete keys it has already processed for its effect and decides how to handle incomplete facts.
/// </remarks>
public sealed class FactOccurrence
{
    /// <summary>The stable activity identity, or null when unavailable.</summary>
    public ContributionId? ActivityId { get; }
    /// <summary>The kind of fact, or null when unavailable.</summary>
    public FactType? FactType { get; }
    /// <summary>The stable identity of the source assigning the discriminator, or null when unavailable.</summary>
    public ContributionId? SourceId { get; }
    /// <summary>The case-sensitive discriminator assigned by the source, or null when unavailable.</summary>
    public string? OccurrenceId { get; }
    /// <summary>Optional information about what caused the fact. It does not participate in key equality.</summary>
    public ContributionOrigin? Origin { get; }
    /// <summary>The key for deduplication, or null if any required component is absent.</summary>
    /// <remarks>A null key provides no evidence that two deliveries describe the same fact.</remarks>
    public OccurrenceKey? Key { get; }

    /// <summary>Describes a fact using the values supplied by the caller.</summary>
    /// <param name="activityId">The stable activity identity, or null.</param>
    /// <param name="factType">The kind of fact, or null.</param>
    /// <param name="sourceId">The stable identity of the source assigning the discriminator, or null.</param>
    /// <param name="occurrenceId">An opaque, nonblank discriminator with no surrounding whitespace, or null.</param>
    /// <param name="origin">The optional description of the cause of the fact.</param>
    /// <exception cref="ArgumentException">A supplied discriminator is blank or has surrounding whitespace.</exception>
    public FactOccurrence(ContributionId? activityId, FactType? factType, ContributionId? sourceId,
        string? occurrenceId, ContributionOrigin? origin = null)
    {
        ActivityId = activityId;
        FactType = factType;
        SourceId = sourceId;
        OccurrenceId = occurrenceId is null ? null : IdentifierRules.ValidatePart(occurrenceId, nameof(occurrenceId));
        Origin = origin;

        if (activityId is not null && factType is not null && sourceId is not null && OccurrenceId is not null)
            Key = new OccurrenceKey(activityId, factType, sourceId, OccurrenceId);
    }
}
