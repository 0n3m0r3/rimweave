using RimWeave.Contributions;

namespace RimWeave.Equipment;

/// <summary>Passively observes attributed equipment contributions in scopes selected by the caller.</summary>
/// <remarks>
/// Read on the owning domain's thread. The observations leave gameplay decisions and contribution
/// storage with their owners. Provider exceptions propagate to the caller.
/// </remarks>
public static class EquipmentOperations
{
    /// <summary>Reads one exact contribution for a requested key and target instance.</summary>
    /// <remarks>Unreadable metadata takes precedence over a key mismatch or missing identity.</remarks>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    /// <exception cref="InvalidOperationException">The source exposes null metadata, a null key or an undefined state.</exception>
    public static EquipmentReadResult<TTarget> Read<TTarget>(
        IEquipmentActionContribution<TTarget> source,
        TTarget target,
        EquipmentActionKey action)
        where TTarget : class
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(action);

        ContributionMetadata metadata = source.Metadata
            ?? throw new InvalidOperationException("An equipment action contribution must expose non-null metadata.");
        if (metadata.LoadError is not null)
            return new EquipmentReadResult<TTarget>(EquipmentReadStatus.InvalidMetadata, target, action, source);

        if (ReadAction(source) != action)
            return new EquipmentReadResult<TTarget>(EquipmentReadStatus.ActionMismatch, target, action, source);

        return ReadMatch(source, target, action, metadata.Identity, metadata.Origin);
    }

    /// <summary>Reads each distinct contribution declaring the requested key in the supplied scope.</summary>
    /// <remarks>
    /// Repeated instances are deduplicated by reference. Distinct instances are preserved, including
    /// sources with equal identities. Unreadable metadata anywhere in the scope prevents state reads.
    /// A matching key on a different target produces a target mismatch observation.
    /// </remarks>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    /// <exception cref="ArgumentException">The sequence contains a null contribution.</exception>
    /// <exception cref="InvalidOperationException">A source exposes null metadata, a null key or an undefined state.</exception>
    public static ScopedEquipmentReadResult<TSource, TTarget> Read<TSource, TTarget>(
        IEnumerable<TSource> candidates,
        TTarget target,
        EquipmentActionKey action)
        where TSource : class, IEquipmentActionContribution<TTarget>
        where TTarget : class
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(action);

        var matches = new List<(TSource Source, ContributionId? Identity, ContributionOrigin? Origin)>();
        ContributionLookupResult<TSource> lookup = ContributionResolver.ResolveWhere(
            candidates,
            static candidate => candidate.Metadata,
            (candidate, metadata) =>
            {
                if (ReadAction(candidate) != action)
                    return false;

                matches.Add((candidate, metadata.Identity, metadata.Origin));
                return true;
            });

        if (lookup.Status == ContributionLookupStatus.InvalidMetadata || matches.Count == 0)
            return new ScopedEquipmentReadResult<TSource, TTarget>(lookup, []);

        var readings = new List<EquipmentReadResult<TTarget>>(matches.Count);
        foreach (var (source, identity, origin) in matches)
            readings.Add(ReadMatch(source, target, action, identity, origin));

        return new ScopedEquipmentReadResult<TSource, TTarget>(lookup, readings.AsReadOnly());
    }

    private static EquipmentReadResult<TTarget> ReadMatch<TTarget>(
        IEquipmentActionContribution<TTarget> source,
        TTarget target,
        EquipmentActionKey action,
        ContributionId? identity,
        ContributionOrigin? origin)
        where TTarget : class
    {
        if (identity is null)
            return new EquipmentReadResult<TTarget>(EquipmentReadStatus.MissingIdentity, target, action, source);

        TTarget? observedTarget = source.Target;
        if (observedTarget is not null && !ReferenceEquals(observedTarget, target))
        {
            return new EquipmentReadResult<TTarget>(
                EquipmentReadStatus.TargetMismatch, target, action, source, observedTarget, identity, origin);
        }

        EquipmentReadStatus status = source.Read() switch
        {
            EquipmentActionState.ProviderUnavailable => EquipmentReadStatus.ProviderUnavailable,
            EquipmentActionState.TargetUnavailable => EquipmentReadStatus.TargetUnavailable,
            EquipmentActionState.Neutral or EquipmentActionState.CapabilityProvided or EquipmentActionState.ActionRestricted
                when observedTarget is null => EquipmentReadStatus.TargetUnavailable,
            EquipmentActionState.Neutral => EquipmentReadStatus.Neutral,
            EquipmentActionState.CapabilityProvided => EquipmentReadStatus.CapabilityProvided,
            EquipmentActionState.ActionRestricted => EquipmentReadStatus.ActionRestricted,
            _ => throw new InvalidOperationException("An equipment action contribution must return a defined state.")
        };

        return new EquipmentReadResult<TTarget>(status, target, action, source, observedTarget, identity, origin);
    }

    private static EquipmentActionKey ReadAction<TTarget>(IEquipmentActionContribution<TTarget> source)
        where TTarget : class =>
        source.Action ?? throw new InvalidOperationException("An equipment action contribution must expose a non-null key.");
}
