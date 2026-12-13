using RimWeave.Contributions;

namespace RimWeave.Activities;

/// <summary>An attributed snapshot of a passive activity description.</summary>
/// <remarks>
/// The lists are read-only copies in order of first occurrence. An instance may have several
/// distinct roles. Items and supports are deduplicated independently. The referenced objects stay
/// owned by their providers.
/// </remarks>
public sealed class ActivityDescriptionSnapshot<TParticipant, TItem, TSupport, TLocation>
    where TParticipant : class
    where TItem : class
    where TSupport : class
    where TLocation : class
{
    /// <summary>The attribution reported when the description was read.</summary>
    public ContributionId Identity { get; }

    /// <summary>The declared activity key.</summary>
    public ActivityKey Activity { get; }

    /// <summary>The explicit participant and role assignments.</summary>
    public IReadOnlyList<ActivityParticipant<TParticipant>> Participants { get; }

    /// <summary>The objects used in the activity.</summary>
    public IReadOnlyList<TItem> UsedItems { get; }

    /// <summary>The supports used for the activity.</summary>
    public IReadOnlyList<TSupport> Supports { get; }

    /// <summary>The declared place, if any.</summary>
    public TLocation? Location { get; }

    internal ActivityDescriptionSnapshot(
        IActivityDescription<TParticipant, TItem, TSupport, TLocation> source,
        ContributionId identity)
    {
        Identity = identity;
        Activity = source.Activity
            ?? throw new InvalidOperationException("An available description must expose an activity key.");
        Participants = CopyDistinct(source.Participants, EqualityComparer<ActivityParticipant<TParticipant>>.Default);
        UsedItems = CopyDistinct<TItem>(source.UsedItems, ReferenceEqualityComparer.Instance);
        Supports = CopyDistinct<TSupport>(source.Supports, ReferenceEqualityComparer.Instance);
        Location = source.Location;
    }

    /// <summary>Checks whether the exact instance has an explicitly assigned role.</summary>
    public bool HasParticipant(TParticipant participant)
    {
        ArgumentNullException.ThrowIfNull(participant);
        return Participants.Any(assignment => ReferenceEquals(assignment.Participant, participant));
    }

    /// <summary>Checks whether the exact item instance is used in the activity.</summary>
    public bool UsesItem(TItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return UsedItems.Contains(item, ReferenceEqualityComparer.Instance);
    }

    /// <summary>Checks whether the exact support instance is used for the activity.</summary>
    public bool UsesSupport(TSupport support)
    {
        ArgumentNullException.ThrowIfNull(support);
        return Supports.Contains(support, ReferenceEqualityComparer.Instance);
    }

    /// <summary>Checks whether the declared location is the exact queried instance.</summary>
    public bool IsAt(TLocation location)
    {
        ArgumentNullException.ThrowIfNull(location);
        return ReferenceEquals(Location, location);
    }

    private static IReadOnlyList<T> CopyDistinct<T>(IReadOnlyList<T> entries, IEqualityComparer<T> comparer)
        where T : class
    {
        if (entries is null)
            throw new InvalidOperationException("An available description must expose non-null lists.");

        var seen = new HashSet<T>(comparer);
        var snapshot = new List<T>();
        foreach (T entry in entries)
        {
            if (entry is null)
                throw new InvalidOperationException("Description lists must not contain null entries.");

            if (seen.Add(entry))
                snapshot.Add(entry);
        }

        return snapshot.AsReadOnly();
    }
}
