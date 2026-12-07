using RimWeave.Contributions;

namespace RimWeave.Activities;

/// <summary>Passively reads activity descriptions in a scope selected by the caller.</summary>
/// <remarks>Provider exceptions propagate. Use the owning domain's mutation thread.</remarks>
public static class ActivityDescriptionOperations
{
    /// <summary>Reads the exact description after checking attribution and availability.</summary>
    public static ActivityDescriptionReadResult<TParticipant, TItem, TSupport, TLocation> Read<TParticipant, TItem, TSupport, TLocation>(
        IActivityDescription<TParticipant, TItem, TSupport, TLocation> source)
        where TParticipant : class
        where TItem : class
        where TSupport : class
        where TLocation : class
    {
        ArgumentNullException.ThrowIfNull(source);

        ContributionMetadata metadata = source.Metadata
            ?? throw new InvalidOperationException("An activity description must expose non-null metadata.");
        ActivityDescriptionReadStatus status = GetReadStatus(source, metadata);
        var description = status == ActivityDescriptionReadStatus.Available
            ? new ActivityDescriptionSnapshot<TParticipant, TItem, TSupport, TLocation>(source, metadata.Identity!)
            : null;

        return new ActivityDescriptionReadResult<TParticipant, TItem, TSupport, TLocation>(source, status, description);
    }

    /// <summary>Resolves an attribution in the supplied scope and reads the unique matching instance.</summary>
    /// <remarks>Invalid metadata or multiple distinct identity matches prevent the read.</remarks>
    public static ScopedActivityDescriptionReadResult<TParticipant, TItem, TSupport, TLocation> Read<TParticipant, TItem, TSupport, TLocation>(
        IEnumerable<IActivityDescription<TParticipant, TItem, TSupport, TLocation>> candidates,
        ContributionId identity)
        where TParticipant : class
        where TItem : class
        where TSupport : class
        where TLocation : class
    {
        var lookup = ContributionResolver.Resolve(candidates, identity);
        var reading = lookup.Status == ContributionLookupStatus.Found ? Read(lookup.Matches[0]) : null;
        return new ScopedActivityDescriptionReadResult<TParticipant, TItem, TSupport, TLocation>(lookup, reading);
    }

    /// <summary>Finds descriptions that explicitly name the exact participant instance.</summary>
    /// <remarks>
    /// Repeated candidate references are visited once. Results retain all observed matches and
    /// identify candidates skipped because their attribution or description is unavailable.
    /// </remarks>
    public static ActivityParticipantLookupResult<IActivityDescription<TParticipant, TItem, TSupport, TLocation>>
        FindByParticipant<TParticipant, TItem, TSupport, TLocation>(
            IEnumerable<IActivityDescription<TParticipant, TItem, TSupport, TLocation>> candidates,
            TParticipant participant)
        where TParticipant : class
        where TItem : class
        where TSupport : class
        where TLocation : class
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(participant);

        var missingIdentity = new List<IActivityDescription<TParticipant, TItem, TSupport, TLocation>>();
        var unavailable = new List<IActivityDescription<TParticipant, TItem, TSupport, TLocation>>();
        var lookup = ContributionResolver.ResolveWhere(
            candidates,
            static candidate => candidate.Metadata,
            (candidate, metadata) =>
            {
                if (metadata.Identity is null)
                {
                    missingIdentity.Add(candidate);
                    return false;
                }

                if (!candidate.IsAvailable)
                {
                    unavailable.Add(candidate);
                    return false;
                }

                var participants = candidate.Participants
                    ?? throw new InvalidOperationException("An available description must expose a participant list.");
                return participants.Any(assignment => ReferenceEquals(assignment.Participant, participant));
            });

        return new ActivityParticipantLookupResult<IActivityDescription<TParticipant, TItem, TSupport, TLocation>>(
            lookup, missingIdentity, unavailable);
    }

    private static ActivityDescriptionReadStatus GetReadStatus<TParticipant, TItem, TSupport, TLocation>(
        IActivityDescription<TParticipant, TItem, TSupport, TLocation> source,
        ContributionMetadata metadata)
        where TParticipant : class
        where TItem : class
        where TSupport : class
        where TLocation : class
    {
        if (metadata.LoadError is not null)
            return ActivityDescriptionReadStatus.InvalidMetadata;

        if (metadata.Identity is null)
            return ActivityDescriptionReadStatus.MissingIdentity;

        return source.IsAvailable
            ? ActivityDescriptionReadStatus.Available
            : ActivityDescriptionReadStatus.ProviderUnavailable;
    }
}
