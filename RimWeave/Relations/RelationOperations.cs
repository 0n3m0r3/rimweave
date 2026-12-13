using RimWeave.Contributions;

namespace RimWeave.Relations;

/// <summary>Passively inspects links declared by providers in a caller-selected scope.</summary>
public static class RelationOperations
{
    /// <summary>Reads one exact relation instance for the expected kind and ordered participants.</summary>
    /// <remarks>
    /// Participants are compared by reference. The provider's motivation is read only for an
    /// attributed, active link with both participants available. Provider exceptions propagate.
    /// </remarks>
    public static RelationReadResult<TParticipant, TMotivation> Read<TParticipant, TMotivation>(
        IDirectedRelation<TParticipant, TMotivation> relation,
        TParticipant source,
        TParticipant target,
        RelationKey key)
        where TParticipant : class
        where TMotivation : class
    {
        ArgumentNullException.ThrowIfNull(relation);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(key);

        ContributionMetadata metadata = relation.Metadata
            ?? throw new InvalidOperationException("A directed relation must expose non-null metadata.");
        if (metadata.LoadError is not null)
            return new(RelationReadStatus.InvalidMetadata);

        RelationKey declaredKey = ReadKey(relation);
        if (declaredKey != key)
            return new(RelationReadStatus.RelationMismatch);

        if (metadata.Identity is not { } identity)
            return new(RelationReadStatus.MissingIdentity);

        TParticipant? observedSource = relation.Source;
        TParticipant? observedTarget = relation.Target;
        if (IsDifferentParticipant(observedSource, source) || IsDifferentParticipant(observedTarget, target))
            return new(RelationReadStatus.ParticipantMismatch);

        RelationState state = relation.State;
        switch (state)
        {
            case RelationState.ProviderUnavailable:
                return new(RelationReadStatus.ProviderUnavailable);
            case RelationState.ParticipantUnavailable:
                return new(RelationReadStatus.ParticipantUnavailable);
            case RelationState.Inactive:
            case RelationState.Active:
                break;
            default:
                throw new InvalidOperationException("A directed relation must expose a defined RelationState value.");
        }

        if (observedSource is null || observedTarget is null)
            return new(RelationReadStatus.ParticipantUnavailable);
        if (state == RelationState.Inactive)
            return new(RelationReadStatus.Inactive);

        RelationRoleKey sourceRole = relation.SourceRole
            ?? throw new InvalidOperationException("A directed relation must expose a non-null source role.");
        RelationRoleKey targetRole = relation.TargetRole
            ?? throw new InvalidOperationException("A directed relation must expose a non-null target role.");

        return new(RelationReadStatus.Active, new DirectedRelationValue<TParticipant, TMotivation>(
            identity, declaredKey, observedSource, sourceRole, observedTarget, targetRole, relation.Motivation));
    }

    /// <summary>Looks up the unique relation for an ordered pair and kind, optionally narrowed by contribution identity.</summary>
    /// <remarks>
    /// The supplied scope is authoritative. Known endpoints must match by reference in order. A missing
    /// endpoint remains a potential match so its unavailability can be reported. Repeated references count
    /// once, multiple distinct matches are ambiguous, and invalid metadata anywhere in scope takes precedence.
    /// State, roles and motivation are read only when the lookup succeeds.
    /// </remarks>
    public static ScopedRelationReadResult<TParticipant, TMotivation> Read<TParticipant, TMotivation>(
        IEnumerable<IDirectedRelation<TParticipant, TMotivation>> candidates,
        TParticipant source,
        TParticipant target,
        RelationKey key,
        ContributionId? contributionId = null)
        where TParticipant : class
        where TMotivation : class
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(key);

        var lookup = ContributionResolver.ResolveWhere(
            candidates,
            static candidate => candidate.Metadata,
            (candidate, metadata) => (contributionId is null || metadata.Identity == contributionId)
                && ReadKey(candidate) == key
                && !IsDifferentParticipant(candidate.Source, source)
                && !IsDifferentParticipant(candidate.Target, target));

        if (lookup.Status != ContributionLookupStatus.Found)
            return new(lookup, null);

        return new(lookup, Read(lookup.Matches[0], source, target, key));
    }

    private static RelationKey ReadKey<TParticipant, TMotivation>(IDirectedRelation<TParticipant, TMotivation> relation)
        where TParticipant : class
        where TMotivation : class =>
        relation.Relation ?? throw new InvalidOperationException("A directed relation must expose a non-null relation key.");

    private static bool IsDifferentParticipant<TParticipant>(TParticipant? observed, TParticipant requested)
        where TParticipant : class =>
        observed is not null && !ReferenceEquals(observed, requested);
}
