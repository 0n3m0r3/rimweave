using RimWeave.Contributions;
using RimWeave.Occurrences;
using Xunit;

namespace RimWeave.Tests.Occurrences;

public sealed class FactOccurrenceTests
{
    private static readonly ContributionId Activity = new("example.activities", "Run-17");
    private static readonly FactType Progress = new("example.progress", "StepCompleted");
    private static readonly ContributionId Source = new("example.provider", "Sequence");

    [Fact]
    public void TwoConsumers_RecognizeReplaysInDifferentOrdersAndKeepBothSequencesAtOneTick()
    {
        var first = new FactOccurrence(Activity, Progress, Source, "2048/1");
        var second = new FactOccurrence(Activity, Progress, Source, "2048/2");
        var firstReplay = new FactOccurrence(
            new ContributionId("EXAMPLE.ACTIVITIES", "Run-17"),
            new FactType("EXAMPLE.PROGRESS", "StepCompleted"),
            new ContributionId("EXAMPLE.PROVIDER", "Sequence"),
            "2048/1");

        var firstKey = Assert.IsType<OccurrenceKey>(first.Key);
        var secondKey = Assert.IsType<OccurrenceKey>(second.Key);
        var replayKey = Assert.IsType<OccurrenceKey>(firstReplay.Key);
        var journal = new HashSet<OccurrenceKey>();
        var tally = new HashSet<OccurrenceKey>();

        Assert.NotSame(firstKey, replayKey);
        Assert.Equal(firstKey, replayKey);
        Assert.True(journal.Add(firstKey));
        Assert.True(journal.Add(secondKey));
        Assert.False(journal.Add(replayKey));
        Assert.True(tally.Add(secondKey));
        Assert.True(tally.Add(replayKey));
        Assert.False(tally.Add(firstKey));
        Assert.True(journal.SetEquals(tally));
    }

    [Fact]
    public void Key_DistinguishesEveryIdentityComponent()
    {
        var occurrence = new FactOccurrence(Activity, Progress, Source, "Sequence-A");
        var key = Assert.IsType<OccurrenceKey>(occurrence.Key);

        Assert.Equal(Activity, key.ActivityId);
        Assert.Equal(Progress, key.FactType);
        Assert.Equal(Source, key.SourceId);
        Assert.Equal("Sequence-A", key.OccurrenceId);

        Assert.NotEqual(key, new FactOccurrence(
            new ContributionId(Activity.OwnerId, "run-17"), Progress, Source, "Sequence-A").Key);
        Assert.NotEqual(key, new FactOccurrence(
            Activity, new FactType(Progress.NamespaceId, "stepCompleted"), Source, "Sequence-A").Key);
        Assert.NotEqual(key, new FactOccurrence(
            Activity, new FactType("other.vocabulary", Progress.LocalId), Source, "Sequence-A").Key);
        Assert.NotEqual(key, new FactOccurrence(
            Activity, Progress, new ContributionId("other.provider", Source.LocalId), "Sequence-A").Key);
        Assert.NotEqual(key, new FactOccurrence(
            Activity, Progress, new ContributionId(Source.OwnerId, "sequence"), "Sequence-A").Key);
        Assert.NotEqual(key, new FactOccurrence(Activity, Progress, Source, "sequence-A").Key);
    }

    [Fact]
    public void Origin_IsRetainedIndependentlyOfKeyEquality()
    {
        var trigger = new ContributionOrigin(new ContributionOriginType("example.world", "Signal"), "device/3");
        var unknown = new ContributionOrigin(ContributionOriginType.Unknown);
        var attributed = new FactOccurrence(Activity, Progress, Source, "2048/1", trigger);
        var explicitlyUnknown = new FactOccurrence(Activity, Progress, Source, "2048/1", unknown);
        var undeclared = new FactOccurrence(Activity, Progress, Source, "2048/1");

        Assert.Same(trigger, attributed.Origin);
        Assert.Same(unknown, explicitlyUnknown.Origin);
        Assert.Null(undeclared.Origin);
        var key = Assert.IsType<OccurrenceKey>(attributed.Key);
        Assert.Equal(key, explicitlyUnknown.Key);
        Assert.Equal(key, undeclared.Key);
    }

    [Fact]
    public void MissingComponent_LeavesKeyAbsentEvenWhenProvenanceIsAvailable()
    {
        var origin = new ContributionOrigin(new ContributionOriginType("example.world", "Signal"), "device/3");
        var withoutActivity = new FactOccurrence(null, Progress, Source, "2048/1", origin);
        var withoutType = new FactOccurrence(Activity, null, Source, "2048/1", origin);
        var withoutSource = new FactOccurrence(Activity, Progress, null, "2048/1", origin);
        var withoutDiscriminator = new FactOccurrence(Activity, Progress, Source, null, origin);

        Assert.Null(withoutActivity.ActivityId);
        Assert.Null(withoutType.FactType);
        Assert.Null(withoutSource.SourceId);
        Assert.Null(withoutDiscriminator.OccurrenceId);
        Assert.Same(Activity, withoutSource.ActivityId);
        Assert.Same(Progress, withoutSource.FactType);
        Assert.Equal("2048/1", withoutSource.OccurrenceId);
        Assert.Same(origin, withoutSource.Origin);

        Assert.Null(withoutActivity.Key);
        Assert.Null(withoutType.Key);
        Assert.Null(withoutSource.Key);
        Assert.Null(withoutDiscriminator.Key);
    }

    [Fact]
    public void IdenticalPartialValues_DoNotIdentifyTwoUnknownFacts()
    {
        var first = new FactOccurrence(Activity, Progress, Source, null);
        var second = new FactOccurrence(Activity, Progress, Source, null);

        Assert.NotEqual(first, second);
        Assert.Null(first.Key);
        Assert.Null(second.Key);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \t")]
    [InlineData(" 2048/1")]
    [InlineData("2048/1 ")]
    public void Constructor_RejectsInvalidDiscriminatorsEvenForIncompleteAttribution(string occurrenceId)
    {
        var error = Assert.Throws<ArgumentException>(() =>
            new FactOccurrence(Activity, Progress, null, occurrenceId));

        Assert.Equal("occurrenceId", error.ParamName);
    }

    [Fact]
    public void ConstructionAndReads_CanUseSharedValuesConcurrently()
    {
        var shared = new FactOccurrence(Activity, Progress, Source, "2048/1");
        var key = Assert.IsType<OccurrenceKey>(shared.Key);

        Parallel.For(0, 64, _ =>
        {
            var replay = new FactOccurrence(Activity, Progress, Source, "2048/1");
            var next = new FactOccurrence(Activity, Progress, Source, "2048/2");
            Assert.Same(key, shared.Key);
            Assert.Equal(key, replay.Key);
            Assert.NotEqual(key, next.Key);
        });
    }
}
