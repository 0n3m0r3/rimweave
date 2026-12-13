using RimWeave.Contributions;

namespace RimWeave.Progress;

/// <summary>An immutable, attributed observation of one participant's step within an activity.</summary>
/// <remarks>The provider owns the meaning and scope of the supplied identifiers and the meaning of
/// the step. The snapshot describes state at capture time. It does not update or replay that state.</remarks>
public sealed record ParticipantProgressSnapshot
{
    /// <summary>The attribution of the provider that reported the observation.</summary>
    public ContributionId Provider { get; }
    /// <summary>The caller-supplied, case-sensitive identifier of the activity instance.</summary>
    public string ActivityId { get; }
    /// <summary>The caller-supplied, case-sensitive identifier of the participant within the activity.</summary>
    public string ParticipantId { get; }
    /// <summary>The provider's case-sensitive step identifier.</summary>
    public string StepId { get; }
    /// <summary>The provider's time context for the step.</summary>
    public ProgressTiming Timing { get; }
    /// <summary>The reported fraction in [0, 1], or null if unavailable.</summary>
    /// <remarks>A fraction is independent of the duration estimate and carries no completion guarantee.</remarks>
    public double? Fraction { get; }
    /// <summary>Whether the provider reported this participant's step interrupted.</summary>
    public bool IsInterrupted { get; }

    /// <summary>Creates a snapshot from values already determined by the provider.</summary>
    /// <param name="provider">The attribution of the reported observation.</param>
    /// <param name="activityId">The caller-supplied activity instance identifier.</param>
    /// <param name="participantId">The caller-supplied participant identifier.</param>
    /// <param name="stepId">The provider's step identifier.</param>
    /// <param name="timing">The provider's ticks for the step observation.</param>
    /// <param name="fraction">A finite fraction in [0, 1], or null if unavailable.</param>
    /// <param name="isInterrupted">Whether this participant's step was interrupted at capture time.</param>
    /// <exception cref="ArgumentNullException">The provider, timing or an identifier is null.</exception>
    /// <exception cref="ArgumentException">An identifier is blank or has surrounding whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The fraction is non-finite or outside [0, 1].</exception>
    public ParticipantProgressSnapshot(
        ContributionId provider,
        string activityId,
        string participantId,
        string stepId,
        ProgressTiming timing,
        double? fraction = null,
        bool isInterrupted = false)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(timing);
        ActivityId = IdentifierRules.ValidatePart(activityId, nameof(activityId));
        ParticipantId = IdentifierRules.ValidatePart(participantId, nameof(participantId));
        StepId = IdentifierRules.ValidatePart(stepId, nameof(stepId));
        if (fraction is double value && (!double.IsFinite(value) || value is < 0 or > 1))
            throw new ArgumentOutOfRangeException(nameof(fraction));

        Provider = provider;
        Timing = timing;
        Fraction = fraction;
        IsInterrupted = isInterrupted;
    }
}
