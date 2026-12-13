using System.Runtime.CompilerServices;

namespace RimWeave.Activities;

/// <summary>An explicit assignment of a role to a participant instance.</summary>
/// <remarks>Equality uses participant reference identity and role key value equality.</remarks>
public sealed record ActivityParticipant<TParticipant> where TParticipant : class
{
    /// <summary>The exact participant instance.</summary>
    public TParticipant Participant { get; }

    /// <summary>The declared role of this participant in the activity.</summary>
    public ActivityRoleKey Role { get; }

    /// <summary>Pairs a participant reference with an explicit role.</summary>
    public ActivityParticipant(TParticipant participant, ActivityRoleKey role)
    {
        ArgumentNullException.ThrowIfNull(participant);
        ArgumentNullException.ThrowIfNull(role);

        Participant = participant;
        Role = role;
    }

    /// <summary>Checks whether both assignments name the same instance and role.</summary>
    public bool Equals(ActivityParticipant<TParticipant>? other) =>
        other is not null && ReferenceEquals(Participant, other.Participant) && Role == other.Role;

    /// <summary>Hashes the participant reference and the role key.</summary>
    public override int GetHashCode() => HashCode.Combine(RuntimeHelpers.GetHashCode(Participant), Role);
}
