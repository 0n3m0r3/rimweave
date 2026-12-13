using RimWeave.Contributions;

namespace RimWeave.Progress;

/// <summary>Reads participant progress from snapshots supplied by the caller.</summary>
public static class ParticipantProgressLookup
{
    /// <summary>Finds the snapshot for a participant in an activity without advancing or replaying it.</summary>
    /// <param name="snapshots">The caller's current snapshots, stable during enumeration.</param>
    /// <param name="activityId">The exact, case-sensitive activity identifier.</param>
    /// <param name="participantId">The exact, case-sensitive participant identifier.</param>
    /// <returns>The unique matching snapshot, absence, or ambiguity.</returns>
    /// <exception cref="ArgumentNullException">The collection or an identifier is null.</exception>
    /// <exception cref="ArgumentException">An identifier is blank or has surrounding whitespace,
    /// or the collection contains a null snapshot.</exception>
    /// <remarks>
    /// The caller selects the snapshot scope and supplies stable data for the duration of the read.
    /// A repeated reference counts once. Distinct matching snapshots are ambiguous regardless of
    /// attribution, observation time, interruption state or order. The query enumerates the source
    /// once and retains no collection. Call again with fresh snapshots to observe an update.
    /// </remarks>
    public static ParticipantProgressLookupResult Read(
        IEnumerable<ParticipantProgressSnapshot> snapshots, string activityId, string participantId)
    {
        ArgumentNullException.ThrowIfNull(snapshots);
        IdentifierRules.ValidatePart(activityId, nameof(activityId));
        IdentifierRules.ValidatePart(participantId, nameof(participantId));

        ParticipantProgressSnapshot? match = null;
        var ambiguous = false;
        foreach (var snapshot in snapshots)
        {
            if (snapshot is null)
                throw new ArgumentException("The collection must not contain null snapshots.", nameof(snapshots));
            if (snapshot.ActivityId != activityId || snapshot.ParticipantId != participantId)
                continue;

            match ??= snapshot;
            ambiguous |= !ReferenceEquals(match, snapshot);
        }

        if (ambiguous)
            return new ParticipantProgressLookupResult(ParticipantProgressLookupStatus.Ambiguous);
        if (match is null)
            return new ParticipantProgressLookupResult(ParticipantProgressLookupStatus.NotPresent);

        return new ParticipantProgressLookupResult(ParticipantProgressLookupStatus.Found, match);
    }
}
