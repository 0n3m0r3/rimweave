using RimWeave.Contributions;

namespace RimWeave.Willingness;

/// <summary>A provider-owned source of willingness observations for an explicit context.</summary>
/// <remarks>
/// Reading the metadata and the observation must be passive and free of side effects.
/// The extension owns evaluation, reevaluation, boundaries and any action in response to withdrawal.
/// </remarks>
/// <typeparam name="TParticipant">The reference type representing the subject and participants.</typeparam>
public interface IWillingnessContribution<TParticipant> : IContribution
    where TParticipant : class
{
    /// <summary>Observes the available context-bound stance and withdrawal state, or reports unavailability.</summary>
    /// <returns>A non-null snapshot from the extension.</returns>
    WillingnessReading<TParticipant> Read();
}
