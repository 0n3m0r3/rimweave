using RimWeave.Contributions;

namespace RimWeave.Relations;

/// <summary>The outcome of inspecting a directed relation.</summary>
public enum RelationReadStatus
{
    /// <summary>The provider declares a link that is currently inactive.</summary>
    Inactive,

    /// <summary>An active attributed link was observed in the requested direction.</summary>
    Active,

    /// <summary>The provider's saved metadata is unavailable.</summary>
    InvalidMetadata,

    /// <summary>The provider has not assigned a contribution identity.</summary>
    MissingIdentity,

    /// <summary>The relation kind differs from the requested kind.</summary>
    RelationMismatch,

    /// <summary>A known endpoint differs from the requested endpoint at its position in the link.</summary>
    ParticipantMismatch,

    /// <summary>At least one participant is missing or reported unavailable.</summary>
    ParticipantUnavailable,

    /// <summary>The provider or its underlying storage is unavailable.</summary>
    ProviderUnavailable
}

/// <summary>A passive snapshot of an active relation, with references to its participants and optional motivation.</summary>
public sealed class DirectedRelationValue<TParticipant, TMotivation>
    where TParticipant : class
    where TMotivation : class
{
    /// <summary>The identity declared by the provider.</summary>
    public ContributionId Identity { get; }

    /// <summary>The link's declared kind.</summary>
    public RelationKey Relation { get; }

    /// <summary>The instance at the source endpoint.</summary>
    public TParticipant Source { get; }

    /// <summary>The source participant's declared role.</summary>
    public RelationRoleKey SourceRole { get; }

    /// <summary>The instance at the target endpoint.</summary>
    public TParticipant Target { get; }

    /// <summary>The target participant's declared role.</summary>
    public RelationRoleKey TargetRole { get; }

    /// <summary>The motivating reference supplied by the provider, if any.</summary>
    public TMotivation? Motivation { get; }

    internal DirectedRelationValue(
        ContributionId identity,
        RelationKey relation,
        TParticipant source,
        RelationRoleKey sourceRole,
        TParticipant target,
        RelationRoleKey targetRole,
        TMotivation? motivation)
    {
        Identity = identity;
        Relation = relation;
        Source = source;
        SourceRole = sourceRole;
        Target = target;
        TargetRole = targetRole;
        Motivation = motivation;
    }
}

/// <summary>The outcome of reading one exact relation instance.</summary>
public sealed class RelationReadResult<TParticipant, TMotivation>
    where TParticipant : class
    where TMotivation : class
{
    /// <summary>The observed read status.</summary>
    public RelationReadStatus Status { get; }

    /// <summary>The observed link when active, or null otherwise.</summary>
    public DirectedRelationValue<TParticipant, TMotivation>? Value { get; }

    internal RelationReadResult(
        RelationReadStatus status, DirectedRelationValue<TParticipant, TMotivation>? value = null)
    {
        Status = status;
        Value = value;
    }
}

/// <summary>The contribution lookup and the passive outcome for its unique match, when available.</summary>
public sealed class ScopedRelationReadResult<TParticipant, TMotivation>
    where TParticipant : class
    where TMotivation : class
{
    /// <summary>The read-only lookup snapshot in the caller's scope.</summary>
    public ContributionLookupResult<IDirectedRelation<TParticipant, TMotivation>> Lookup { get; }

    /// <summary>The read outcome when the lookup found exactly one match and no invalid metadata.</summary>
    public RelationReadResult<TParticipant, TMotivation>? Reading { get; }

    /// <summary>The observed active link when both lookup and reading succeeded, or null otherwise.</summary>
    public DirectedRelationValue<TParticipant, TMotivation>? Value => Reading?.Value;

    internal ScopedRelationReadResult(
        ContributionLookupResult<IDirectedRelation<TParticipant, TMotivation>> lookup,
        RelationReadResult<TParticipant, TMotivation>? reading)
    {
        Lookup = lookup;
        Reading = reading;
    }
}
