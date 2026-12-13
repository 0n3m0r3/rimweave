namespace RimWeave.Progress;

/// <summary>Caller-supplied tick context for an observation of one participant's step.</summary>
/// <remarks>The provider supplies both ticks from the same clock. A duration is an estimate and
/// may already have elapsed when the snapshot is captured.</remarks>
public sealed record ProgressTiming
{
    /// <summary>The nonnegative tick at which the participant entered the step.</summary>
    public long StepStartedAtTick { get; }
    /// <summary>The tick at which the provider captured the snapshot.</summary>
    public long ObservedAtTick { get; }
    /// <summary>The expected step duration in ticks, or null when unknown.</summary>
    public long? ExpectedDurationTicks { get; }

    /// <summary>Records the time of a step observation using the provider's simulation ticks.</summary>
    /// <param name="stepStartedAtTick">The tick at which the participant entered the step.</param>
    /// <param name="observedAtTick">The tick at which the snapshot was captured.</param>
    /// <param name="expectedDurationTicks">The estimated duration, including zero for an instantaneous step,
    /// or null when unknown.</param>
    /// <exception cref="ArgumentOutOfRangeException">A tick or duration is negative,
    /// or the observation predates the start of the step.</exception>
    public ProgressTiming(long stepStartedAtTick, long observedAtTick, long? expectedDurationTicks = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(stepStartedAtTick);
        ArgumentOutOfRangeException.ThrowIfLessThan(observedAtTick, stepStartedAtTick);
        if (expectedDurationTicks is < 0)
            throw new ArgumentOutOfRangeException(nameof(expectedDurationTicks));

        StepStartedAtTick = stepStartedAtTick;
        ObservedAtTick = observedAtTick;
        ExpectedDurationTicks = expectedDurationTicks;
    }
}
