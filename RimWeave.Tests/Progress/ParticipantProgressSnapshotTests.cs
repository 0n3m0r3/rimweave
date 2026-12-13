using RimWeave.Contributions;
using RimWeave.Progress;
using Xunit;

namespace RimWeave.Tests.Progress;

public class ParticipantProgressSnapshotTests
{
    private static readonly ContributionId Provider = new("Example.Training", "movement");

    [Theory]
    [InlineData(null)]
    [InlineData(0d)]
    [InlineData(0.25d)]
    [InlineData(1d)]
    public void PreservesReportedFractionWithUnknownDuration(double? fraction)
    {
        var timing = new ProgressTiming(12, 31);

        var snapshot = new ParticipantProgressSnapshot(Provider, "Lesson", "Student", "Practice", timing, fraction);

        Assert.Equal("example.training", snapshot.Provider.OwnerId);
        Assert.Equal("movement", snapshot.Provider.LocalId);
        Assert.Equal("Lesson", snapshot.ActivityId);
        Assert.Equal("Student", snapshot.ParticipantId);
        Assert.Equal("Practice", snapshot.StepId);
        Assert.Equal(12, snapshot.Timing.StepStartedAtTick);
        Assert.Equal(31, snapshot.Timing.ObservedAtTick);
        Assert.Null(snapshot.Timing.ExpectedDurationTicks);
        Assert.Equal(fraction, snapshot.Fraction);
        Assert.False(snapshot.IsInterrupted);
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(40, 100, 25)]
    [InlineData(long.MaxValue, long.MaxValue, long.MaxValue)]
    public void RetainsReportedTimingWithoutInferringProgress(long start, long observed, long duration)
    {
        var timing = new ProgressTiming(start, observed, duration);

        var snapshot = new ParticipantProgressSnapshot(Provider, "lesson", "student", "practice", timing);

        Assert.Equal(start, snapshot.Timing.StepStartedAtTick);
        Assert.Equal(observed, snapshot.Timing.ObservedAtTick);
        Assert.Equal(duration, snapshot.Timing.ExpectedDurationTicks);
        Assert.Null(snapshot.Fraction);
    }

    [Theory]
    [InlineData(-1L, 0L, null, "stepStartedAtTick")]
    [InlineData(0L, -1L, null, "observedAtTick")]
    [InlineData(5L, 4L, 1L, "observedAtTick")]
    [InlineData(1L, 2L, -1L, "expectedDurationTicks")]
    public void RejectsInvalidTiming(long start, long observed, long? duration, string parameter)
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => new ProgressTiming(start, observed, duration));

        Assert.Equal(parameter, error.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(" leading")]
    [InlineData("trailing ")]
    public void RejectsInvalidIdentifiers(string? id)
    {
        var timing = new ProgressTiming(0, 0);

        Assert.Equal("activityId", Assert.ThrowsAny<ArgumentException>(() =>
            new ParticipantProgressSnapshot(Provider, id!, "student", "practice", timing)).ParamName);
        Assert.Equal("participantId", Assert.ThrowsAny<ArgumentException>(() =>
            new ParticipantProgressSnapshot(Provider, "lesson", id!, "practice", timing)).ParamName);
        Assert.Equal("stepId", Assert.ThrowsAny<ArgumentException>(() =>
            new ParticipantProgressSnapshot(Provider, "lesson", "student", id!, timing)).ParamName);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(-0.01d)]
    [InlineData(1.01d)]
    public void RejectsInvalidFractions(double fraction)
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ParticipantProgressSnapshot(Provider, "lesson", "student", "practice", new ProgressTiming(0, 0), fraction));

        Assert.Equal("fraction", error.ParamName);
    }

    [Fact]
    public void RequiresAttributionAndTiming()
    {
        Assert.Equal("provider", Assert.Throws<ArgumentNullException>(() =>
            new ParticipantProgressSnapshot(null!, "lesson", "student", "practice", new ProgressTiming(0, 0))).ParamName);
        Assert.Equal("timing", Assert.Throws<ArgumentNullException>(() =>
            new ParticipantProgressSnapshot(Provider, "lesson", "student", "practice", null!)).ParamName);
    }
}
