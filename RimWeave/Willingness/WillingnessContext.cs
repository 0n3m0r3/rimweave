namespace RimWeave.Willingness;

/// <summary>A snapshot of the explicit context in which an extension reports a subject's willingness.</summary>
/// <typeparam name="TParticipant">The reference type representing the subject and participants.</typeparam>
public sealed class WillingnessContext<TParticipant>
    where TParticipant : class
{
    private readonly HashSet<TParticipant> _participantSet;

    /// <summary>The subject whose willingness is described.</summary>
    public TParticipant Subject { get; }

    /// <summary>The participants as supplied by the caller. The subject is tracked separately.</summary>
    public IReadOnlyList<TParticipant> Participants { get; }

    /// <summary>The activity to which the context applies.</summary>
    public WillingnessActivityKey Activity { get; }

    /// <summary>The subject's declared role in the activity, if supplied.</summary>
    public WillingnessRoleKey? Role { get; }

    /// <summary>The extension's current condition or revision marker, if supplied.</summary>
    public ConditionToken? ConditionToken { get; }

    /// <summary>Captures the supplied context without modifying or discovering participants.</summary>
    /// <param name="subject">The exact subject instance.</param>
    /// <param name="participants">The participant instances supplied for this context.</param>
    /// <param name="activity">The activity key.</param>
    /// <param name="role">The optional role key.</param>
    /// <param name="conditionToken">The optional marker for the conditions chosen by the extension.</param>
    /// <exception cref="ArgumentNullException">The subject, participants sequence or activity is null.</exception>
    /// <exception cref="ArgumentException">The sequence contains a null participant.</exception>
    public WillingnessContext(
        TParticipant subject,
        IEnumerable<TParticipant> participants,
        WillingnessActivityKey activity,
        WillingnessRoleKey? role = null,
        ConditionToken? conditionToken = null)
    {
        ArgumentNullException.ThrowIfNull(subject);
        ArgumentNullException.ThrowIfNull(participants);
        ArgumentNullException.ThrowIfNull(activity);

        TParticipant[] snapshot = participants.ToArray();
        if (Array.Exists(snapshot, static participant => participant is null))
            throw new ArgumentException("Participants must not contain null entries.", nameof(participants));

        Subject = subject;
        Participants = Array.AsReadOnly(snapshot);
        _participantSet = new HashSet<TParticipant>(snapshot, ReferenceEqualityComparer.Instance);
        Activity = activity;
        Role = role;
        ConditionToken = conditionToken;
    }

    /// <summary>Checks whether two snapshots describe the same subject, participant membership, activity, role and conditions.</summary>
    /// <remarks>Participant order and repeated references do not affect membership. Subject and participant comparisons use reference identity.</remarks>
    /// <param name="other">The context to compare with this snapshot.</param>
    /// <returns>Whether the contexts match.</returns>
    public bool Matches(WillingnessContext<TParticipant> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return ReferenceEquals(Subject, other.Subject)
            && Activity == other.Activity
            && Role == other.Role
            && ConditionToken == other.ConditionToken
            && _participantSet.SetEquals(other._participantSet);
    }
}
