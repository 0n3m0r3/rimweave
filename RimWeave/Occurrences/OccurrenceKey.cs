using RimWeave.Contributions;

namespace RimWeave.Occurrences;

/// <summary>The complete value identity of an attributed fact occurrence.</summary>
/// <remarks>
/// Two keys are equal when all four components are equal, regardless of delivery order.
/// Equality relies on the assigning source reusing the same discriminator for a replay and
/// assigning distinct discriminators to distinct occurrences within the activity and fact type.
/// Persist the component values if the identity must survive a reload.
/// </remarks>
public sealed record OccurrenceKey
{
    /// <summary>The stable identity of the activity the fact concerns.</summary>
    public ContributionId ActivityId { get; }
    /// <summary>The kind of fact within the activity.</summary>
    public FactType FactType { get; }
    /// <summary>The stable identity of the source that assigns the occurrence discriminator.</summary>
    public ContributionId SourceId { get; }
    /// <summary>The source-assigned, case-sensitive discriminator within this activity and fact type.</summary>
    public string OccurrenceId { get; }

    internal OccurrenceKey(ContributionId activityId, FactType factType, ContributionId sourceId, string occurrenceId)
    {
        ActivityId = activityId;
        FactType = factType;
        SourceId = sourceId;
        OccurrenceId = occurrenceId;
    }
}
