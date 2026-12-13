using RimWeave.Activities;
using RimWeave.Contributions;
using Xunit;

namespace RimWeave.Tests.Activities;

public sealed class ActivityDescriptionOperationsTests
{
    private static readonly ActivityRoleKey Worker = new("example", "Worker");
    private static readonly ActivityRoleKey Instructor = new("example", "Instructor");

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Read_DescribesSolitaryActivityWithOptionalItem(bool withItem)
    {
        var participant = new Entity("worker");
        var item = new Entity("tool");
        var source = new TestDescription("first")
        {
            Participants = [new(participant, Worker)],
            UsedItems = withItem ? [item] : []
        };

        var result = ActivityDescriptionOperations.Read(source);

        Assert.Equal(ActivityDescriptionReadStatus.Available, result.Status);
        Assert.Same(source, result.Source);
        var description = Assert.IsType<ActivityDescriptionSnapshot<Entity, Entity, Entity, Entity>>(result.Description);
        Assert.Equal(new ContributionId("example", "first"), description.Identity);
        Assert.Equal(source.Activity, description.Activity);
        var assignment = Assert.Single(description.Participants);
        Assert.Same(participant, assignment.Participant);
        Assert.Equal(Worker, assignment.Role);
        Assert.Equal(withItem, description.UsesItem(item));
        Assert.Empty(description.Supports);
        Assert.Null(description.Location);
        Assert.False(description.IsAt(new Entity("anywhere")));
    }

    [Fact]
    public void Read_SnapshotsRolesAndCategoriesUsingReferenceIdentity()
    {
        var firstWorker = new Entity("worker");
        var secondWorker = new Entity("worker");
        var witness = new Entity("worker");
        var firstTool = new Entity("tool");
        var secondTool = new Entity("tool");
        var firstSupport = new Entity("workbench");
        var secondSupport = new Entity("workbench");
        var location = new Entity("workshop");
        var assignments = new List<ActivityParticipant<Entity>>
        {
            new(firstWorker, Worker),
            new(firstWorker, new ActivityRoleKey("EXAMPLE", "Worker")),
            new(secondWorker, Worker),
            new(firstWorker, Instructor)
        };
        var items = new List<Entity> { firstTool, firstTool, secondTool };
        var supports = new List<Entity> { firstSupport, firstSupport, secondSupport };
        var source = new TestDescription("group")
        {
            Participants = assignments,
            UsedItems = items,
            Supports = supports,
            Location = location
        };

        var description = ActivityDescriptionOperations.Read(source).Description!;

        assignments.Clear();
        items.Clear();
        supports.Clear();
        Assert.Collection(description.Participants,
            assignment => Assert.Same(firstWorker, assignment.Participant),
            assignment => Assert.Same(secondWorker, assignment.Participant),
            assignment =>
            {
                Assert.Same(firstWorker, assignment.Participant);
                Assert.Equal(Instructor, assignment.Role);
            });
        Assert.Collection(description.UsedItems, item => Assert.Same(firstTool, item), item => Assert.Same(secondTool, item));
        Assert.Collection(description.Supports, support => Assert.Same(firstSupport, support), support => Assert.Same(secondSupport, support));
        Assert.True(description.HasParticipant(secondWorker));
        Assert.False(description.HasParticipant(witness));
        Assert.True(description.UsesItem(firstTool));
        Assert.False(description.UsesItem(new Entity("tool")));
        Assert.False(description.UsesItem(firstSupport));
        Assert.True(description.UsesSupport(firstSupport));
        Assert.False(description.UsesSupport(new Entity("workbench")));
        Assert.False(description.UsesSupport(firstTool));
        Assert.True(description.IsAt(location));
        Assert.False(description.IsAt(new Entity("workshop")));
        Assert.False(description.IsAt(firstSupport));
    }

    [Fact]
    public void ParticipantAssignment_RequiresAnInstanceAndARole()
    {
        Assert.Throws<ArgumentNullException>("participant", () => new ActivityParticipant<Entity>(null!, Worker));
        Assert.Throws<ArgumentNullException>("role", () => new ActivityParticipant<Entity>(new Entity("worker"), null!));
    }

    [Theory]
    [InlineData(ActivityDescriptionReadStatus.InvalidMetadata)]
    [InlineData(ActivityDescriptionReadStatus.MissingIdentity)]
    [InlineData(ActivityDescriptionReadStatus.ProviderUnavailable)]
    public void Read_ReportsUnavailableAttributionOrContextWithoutReadingPayload(ActivityDescriptionReadStatus expected)
    {
        var source = new TestDescription("provider")
        {
            Metadata = expected switch
            {
                ActivityDescriptionReadStatus.InvalidMetadata => ContributionMetadata.Unavailable("bad save"),
                ActivityDescriptionReadStatus.MissingIdentity => new ContributionMetadata(),
                _ => AttributedMetadata("provider")
            },
            IsAvailable = false,
            ReadParticipants = RejectParticipantsRead
        };

        var result = ActivityDescriptionOperations.Read(source);

        Assert.Equal(expected, result.Status);
        Assert.Null(result.Description);
        Assert.Same(source, result.Source);
    }

    [Fact]
    public void ScopedRead_SelectsByAttributionAndCountsRepeatedReferencesOnce()
    {
        var first = new TestDescription("first");
        var second = new TestDescription("second") { ReadParticipants = RejectParticipantsRead };
        Assert.True(first.Equals(second));

        var result = ActivityDescriptionOperations.Read(new[] { second, first, first }, new ContributionId("EXAMPLE", "first"));
        var absent = ActivityDescriptionOperations.Read(new[] { second, first }, new ContributionId("example", "First"));

        Assert.Equal(ContributionLookupStatus.Found, result.Lookup.Status);
        Assert.Same(first, Assert.Single(result.Lookup.Matches));
        Assert.Same(first, result.Reading!.Source);
        Assert.Equal(new ContributionId("example", "first"), result.Reading.Description!.Identity);
        Assert.Equal(ContributionLookupStatus.NotPresent, absent.Lookup.Status);
        Assert.Null(absent.Reading);
    }

    [Fact]
    public void ScopedRead_PreservesAmbiguityAndInvalidMetadataWithoutReadingPayload()
    {
        var first = new TestDescription("shared") { ReadParticipants = RejectParticipantsRead };
        var second = new TestDescription("shared") { ReadParticipants = RejectParticipantsRead };
        var invalid = new TestDescription("invalid")
        {
            Metadata = ContributionMetadata.Unavailable("bad save"),
            ReadParticipants = RejectParticipantsRead
        };
        var identity = new ContributionId("example", "shared");

        var ambiguous = ActivityDescriptionOperations.Read(new[] { first, first, second }, identity);
        var unreadable = ActivityDescriptionOperations.Read(new[] { first, invalid, invalid }, identity);

        Assert.Equal(ContributionLookupStatus.Ambiguous, ambiguous.Lookup.Status);
        Assert.Collection(ambiguous.Lookup.Matches, source => Assert.Same(first, source), source => Assert.Same(second, source));
        Assert.Null(ambiguous.Reading);
        Assert.Equal(ContributionLookupStatus.InvalidMetadata, unreadable.Lookup.Status);
        Assert.Same(first, Assert.Single(unreadable.Lookup.Matches));
        Assert.Same(invalid, Assert.Single(unreadable.Lookup.InvalidCandidates));
        Assert.Null(unreadable.Reading);
    }

    [Fact]
    public void ScopedRead_ReportsUnavailableUniqueMatch()
    {
        var source = new TestDescription("provider") { IsAvailable = false, ReadParticipants = RejectParticipantsRead };

        var result = ActivityDescriptionOperations.Read(new[] { source }, new ContributionId("example", "provider"));

        Assert.Equal(ContributionLookupStatus.Found, result.Lookup.Status);
        Assert.Equal(ActivityDescriptionReadStatus.ProviderUnavailable, result.Reading!.Status);
        Assert.Null(result.Reading.Description);
    }

    [Fact]
    public void FindByParticipant_UsesOnlyExplicitParticipantReferencesAndKeepsDistinctDescriptions()
    {
        var participant = new Entity("worker");
        var witness = new Entity("worker");
        var first = new TestDescription("first") { Participants = [new(participant, Worker), new(participant, Instructor)] };
        var second = new TestDescription("second") { Participants = [new(participant, Instructor)] };
        var other = new TestDescription("other") { Participants = [new(new Entity("worker"), Worker)] };
        var contextOnly = new TestDescription("context") { UsedItems = [witness], Supports = [witness], Location = witness };
        TestDescription[] scope = [first, first, other, contextOnly, second];

        var found = ActivityDescriptionOperations.FindByParticipant(scope, participant);
        var absent = ActivityDescriptionOperations.FindByParticipant(scope, witness);

        Assert.Collection(found.Lookup.Matches, source => Assert.Same(first, source), source => Assert.Same(second, source));
        Assert.Equal(ContributionLookupStatus.NotPresent, absent.Lookup.Status);
        Assert.Empty(absent.Lookup.Matches);
        Assert.Empty(absent.MissingIdentityCandidates);
        Assert.Empty(absent.UnavailableCandidates);
    }

    [Fact]
    public void FindByParticipant_ReportsIncompleteCandidatesWithoutTreatingThemAsMatches()
    {
        var participant = new Entity("worker");
        var match = new TestDescription("match") { Participants = [new(participant, Worker)] };
        var invalid = new TestDescription("invalid")
        {
            Metadata = ContributionMetadata.Unavailable("bad save"),
            ReadParticipants = RejectParticipantsRead
        };
        var unattributed = new TestDescription("unattributed")
        {
            Metadata = new ContributionMetadata(),
            ReadParticipants = RejectParticipantsRead
        };
        var unavailable = new TestDescription("unavailable")
        {
            IsAvailable = false,
            ReadParticipants = RejectParticipantsRead
        };

        var result = ActivityDescriptionOperations.FindByParticipant(
            new[] { invalid, invalid, unattributed, unattributed, match, unavailable, unavailable }, participant);

        Assert.Equal(ContributionLookupStatus.InvalidMetadata, result.Lookup.Status);
        Assert.Same(match, Assert.Single(result.Lookup.Matches));
        Assert.Same(invalid, Assert.Single(result.Lookup.InvalidCandidates));
        Assert.Same(unattributed, Assert.Single(result.MissingIdentityCandidates));
        Assert.Same(unavailable, Assert.Single(result.UnavailableCandidates));
    }

    private static IReadOnlyList<ActivityParticipant<Entity>> RejectParticipantsRead() =>
        throw new InvalidOperationException("The participants should not be read for this candidate.");

    private static ContributionMetadata AttributedMetadata(string localId)
    {
        var metadata = new ContributionMetadata();
        metadata.AssignIdentity(new ContributionId("example", localId));
        return metadata;
    }

    private sealed record Entity(string Name);

    private sealed class TestDescription(string localId) : IActivityDescription<Entity, Entity, Entity, Entity>
    {
        private readonly IReadOnlyList<ActivityParticipant<Entity>> _participants = [];

        public ContributionMetadata Metadata { get; init; } = AttributedMetadata(localId);
        public bool IsAvailable { get; init; } = true;
        public ActivityKey Activity { get; } = new("example", "Repair");
        public IReadOnlyList<ActivityParticipant<Entity>> Participants
        {
            get => ReadParticipants?.Invoke() ?? _participants;
            init => _participants = value;
        }

        public Func<IReadOnlyList<ActivityParticipant<Entity>>>? ReadParticipants { get; init; }
        public IReadOnlyList<Entity> UsedItems { get; init; } = [];
        public IReadOnlyList<Entity> Supports { get; init; } = [];
        public Entity? Location { get; init; }

        public override bool Equals(object? obj) => obj is TestDescription;
        public override int GetHashCode() => 0;
    }
}
