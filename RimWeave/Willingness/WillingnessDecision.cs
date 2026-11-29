using RimWeave.Contributions;

namespace RimWeave.Willingness;

/// <summary>An attributed observation bound to the context evaluated by its provider.</summary>
/// <typeparam name="TParticipant">The reference type representing the subject and participants.</typeparam>
public sealed class WillingnessDecision<TParticipant>
    where TParticipant : class
{
    /// <summary>The identity assigned to the contribution that reported the observation.</summary>
    public ContributionId Provider { get; }

    /// <summary>The exact context supplied by the provider for this decision.</summary>
    public WillingnessContext<TParticipant> Context { get; }

    /// <summary>The stance reported by the provider.</summary>
    public WillingnessStance Stance { get; }

    /// <summary>The withdrawal state reported by the provider.</summary>
    public WithdrawalState Withdrawal { get; }

    /// <summary>The read-only snapshot of boundaries declared by the provider.</summary>
    public IReadOnlyList<WillingnessBoundaryKey> Boundaries { get; }

    internal WillingnessDecision(
        ContributionId provider,
        WillingnessContext<TParticipant> context,
        WillingnessReading<TParticipant> reading)
    {
        Provider = provider;
        Context = context;
        Stance = reading.Stance;
        Withdrawal = reading.Withdrawal;
        Boundaries = reading.Boundaries;
    }
}
