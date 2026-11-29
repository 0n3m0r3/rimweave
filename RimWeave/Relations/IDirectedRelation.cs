using RimWeave.Contributions;

namespace RimWeave.Relations;

/// <summary>Describes an attributed link from one participant to another.</summary>
/// <remarks>
/// All reads must remain passive. The provider owns the link's state, persistence, reciprocity and
/// any domain rules. Endpoints and roles describe a direction without conferring rights or obligations.
/// </remarks>
/// <typeparam name="TParticipant">The domain type of the participants.</typeparam>
/// <typeparam name="TMotivation">The domain type of an optional motivating object or assignment.</typeparam>
public interface IDirectedRelation<TParticipant, TMotivation> : IContribution
    where TParticipant : class
    where TMotivation : class
{
    /// <summary>The declared kind of this link.</summary>
    RelationKey Relation { get; }

    /// <summary>The source instance, or null if it is unavailable.</summary>
    TParticipant? Source { get; }

    /// <summary>The target instance, or null if it is unavailable.</summary>
    TParticipant? Target { get; }

    /// <summary>The provider's role at the source endpoint.</summary>
    RelationRoleKey SourceRole { get; }

    /// <summary>The provider's role at the target endpoint.</summary>
    RelationRoleKey TargetRole { get; }

    /// <summary>The state reported by the provider for this direction.</summary>
    RelationState State { get; }

    /// <summary>An optional reference that explains the link without establishing or activating it.</summary>
    TMotivation? Motivation => null;
}
