using RimWeave.Contributions;

namespace RimWeave.Activities;

/// <summary>Describes the context of a provider-owned activity.</summary>
/// <remarks>
/// All getters must remain passive. The provider owns the description, chooses its participants
/// and roles, and controls their availability. Read it on the owning domain's mutation thread.
/// </remarks>
public interface IActivityDescription<TParticipant, TItem, TSupport, TLocation> : IContribution
    where TParticipant : class
    where TItem : class
    where TSupport : class
    where TLocation : class
{
    /// <summary>Whether the provider can supply the current description.</summary>
    bool IsAvailable { get; }

    /// <summary>The declared activity key.</summary>
    ActivityKey Activity { get; }

    /// <summary>The explicit participant and role assignments.</summary>
    /// <remarks>Nearby people and witnesses are only participants if the provider explicitly assigns them a role.</remarks>
    IReadOnlyList<ActivityParticipant<TParticipant>> Participants { get; }

    /// <summary>The objects used in the activity, or an empty list.</summary>
    IReadOnlyList<TItem> UsedItems { get; }

    /// <summary>The supports used for the activity, or an empty list.</summary>
    IReadOnlyList<TSupport> Supports { get; }

    /// <summary>The place where the activity occurs, or null when no location is declared.</summary>
    TLocation? Location { get; }
}
