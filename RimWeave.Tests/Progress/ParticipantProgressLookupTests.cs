using RimWeave.Contributions;
using RimWeave.Progress;
using Xunit;

namespace RimWeave.Tests.Progress;

public class ParticipantProgressLookupTests
{
    private static readonly ContributionId Provider = new("example.training", "movement");

    [Fact]
    public void LateReaderFindsBothStepsAndOnlyTheReportedParticipantIsInterrupted()
    {
        var alex = new ParticipantProgressSnapshot(
            Provider, "lesson", "Alex", "warm-up", new ProgressTiming(100, 130, 50), 0.6);
        var sam = new ParticipantProgressSnapshot(
            Provider, "lesson", "Sam", "practice", new ProgressTiming(115, 130));
        ParticipantProgressSnapshot[] snapshots = [alex, sam];

        var lateAlex = ParticipantProgressLookup.Read(snapshots, "lesson", "Alex");
        var lateSam = ParticipantProgressLookup.Read(snapshots, "lesson", "Sam");

        Assert.Equal(ParticipantProgressLookupStatus.Found, lateAlex.Status);
        Assert.Same(alex, lateAlex.Snapshot);
        Assert.Equal(ParticipantProgressLookupStatus.Found, lateSam.Status);
        Assert.Same(sam, lateSam.Snapshot);

        var interrupted = new ParticipantProgressSnapshot(
            Provider, "lesson", "Alex", alex.StepId, new ProgressTiming(100, 140, 50), 0.8, isInterrupted: true);
        snapshots[0] = interrupted;

        var readAgain = ParticipantProgressLookup.Read(snapshots, "lesson", "Alex");
        Assert.Equal(ParticipantProgressLookupStatus.Found, readAgain.Status);
        Assert.Same(interrupted, readAgain.Snapshot);
        Assert.True(interrupted.IsInterrupted);
        Assert.False(lateAlex.Snapshot!.IsInterrupted);
        Assert.Equal(130, lateAlex.Snapshot.Timing.ObservedAtTick);
        Assert.Same(sam, ParticipantProgressLookup.Read(snapshots, "lesson", "Sam").Snapshot);
        Assert.False(sam.IsInterrupted);
    }

    [Theory]
    [InlineData("other-lesson", "Alex")]
    [InlineData("Lesson", "Alex")]
    [InlineData("lesson", "other-participant")]
    [InlineData("lesson", "alex")]
    public void ReportsAbsenceUnlessBothIdentifiersMatch(string activityId, string participantId)
    {
        var snapshot = new ParticipantProgressSnapshot(Provider, "lesson", "Alex", "practice", new ProgressTiming(0, 0));

        var result = ParticipantProgressLookup.Read([snapshot], activityId, participantId);

        Assert.Equal(ParticipantProgressLookupStatus.NotPresent, result.Status);
        Assert.Null(result.Snapshot);
    }

    [Fact]
    public void ReportsAbsenceForEmptyInput()
    {
        var result = ParticipantProgressLookup.Read([], "lesson", "Alex");

        Assert.Equal(ParticipantProgressLookupStatus.NotPresent, result.Status);
        Assert.Null(result.Snapshot);
    }

    [Fact]
    public void CompetingSourcesRemainAmbiguousInEitherOrder()
    {
        var first = new ParticipantProgressSnapshot(Provider, "lesson", "Alex", "practice", new ProgressTiming(0, 10));
        var second = new ParticipantProgressSnapshot(
            new ContributionId("example.other", "movement"), "lesson", "Alex", "warm-up",
            new ProgressTiming(2, 20), isInterrupted: true);

        var forward = ParticipantProgressLookup.Read([first, second], "lesson", "Alex");
        var reverse = ParticipantProgressLookup.Read([second, first], "lesson", "Alex");

        Assert.Equal(ParticipantProgressLookupStatus.Ambiguous, forward.Status);
        Assert.Null(forward.Snapshot);
        Assert.Equal(ParticipantProgressLookupStatus.Ambiguous, reverse.Status);
        Assert.Null(reverse.Snapshot);
    }

    [Fact]
    public void CountsRepeatedReferenceOnceButKeepsDistinctEqualSnapshotsAmbiguous()
    {
        var snapshot = new ParticipantProgressSnapshot(Provider, "lesson", "Alex", "practice", new ProgressTiming(0, 0));
        var equalSnapshot = snapshot with { };

        var repeated = ParticipantProgressLookup.Read([snapshot, snapshot], "lesson", "Alex");
        var distinct = ParticipantProgressLookup.Read([snapshot, snapshot, equalSnapshot], "lesson", "Alex");

        Assert.Equal(ParticipantProgressLookupStatus.Found, repeated.Status);
        Assert.Same(snapshot, repeated.Snapshot);
        Assert.Equal(ParticipantProgressLookupStatus.Ambiguous, distinct.Status);
        Assert.Null(distinct.Snapshot);
    }

    [Fact]
    public void RepeatedReadsEnumerateOnceEachAndReturnTheOriginalObservation()
    {
        var snapshot = new ParticipantProgressSnapshot(Provider, "lesson", "Alex", "practice", new ProgressTiming(0, 4, 10), 0.4);
        var enumerations = 0;
        var source = Snapshots();

        Assert.Same(snapshot, ParticipantProgressLookup.Read(source, "lesson", "Alex").Snapshot);
        Assert.Equal(1, enumerations);
        Assert.Same(snapshot, ParticipantProgressLookup.Read(source, "lesson", "Alex").Snapshot);
        Assert.Equal(2, enumerations);
        Assert.Equal(4, snapshot.Timing.ObservedAtTick);
        Assert.Equal(0.4, snapshot.Fraction);

        IEnumerable<ParticipantProgressSnapshot> Snapshots()
        {
            enumerations++;
            yield return snapshot;
        }
    }

    [Fact]
    public void RejectsNullSourceAndNullSnapshot()
    {
        Assert.Equal("snapshots", Assert.Throws<ArgumentNullException>(() =>
            ParticipantProgressLookup.Read(null!, "lesson", "Alex")).ParamName);
        Assert.Equal("snapshots", Assert.Throws<ArgumentException>(() =>
            ParticipantProgressLookup.Read([null!], "lesson", "Alex")).ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" invalid ")]
    public void ValidatesBothQueryIdentifiersEvenWithNoSnapshots(string? id)
    {
        Assert.Equal("activityId", Assert.ThrowsAny<ArgumentException>(() =>
            ParticipantProgressLookup.Read([], id!, "Alex")).ParamName);
        Assert.Equal("participantId", Assert.ThrowsAny<ArgumentException>(() =>
            ParticipantProgressLookup.Read([], "lesson", id!)).ParamName);
    }
}
