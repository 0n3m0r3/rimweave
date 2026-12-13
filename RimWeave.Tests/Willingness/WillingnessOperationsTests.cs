using RimWeave.Contributions;
using RimWeave.Willingness;
using Xunit;

namespace RimWeave.Tests.Willingness;

public sealed class WillingnessOperationsTests
{
    private static readonly ContributionId Provider = new("test.owner", "decision");
    private static readonly WillingnessActivityKey Activity = new("test.vocabulary", "activity");
    private static readonly WillingnessRoleKey Role = new("test.vocabulary", "role");
    private static readonly ConditionToken Conditions = new("revision A");

    [Theory]
    [InlineData(WillingnessStance.Accepted, WithdrawalState.None)]
    [InlineData(WillingnessStance.Refused, WithdrawalState.None)]
    [InlineData(WillingnessStance.Bounded, WithdrawalState.Requested)]
    [InlineData(WillingnessStance.Bounded, WithdrawalState.Executed)]
    [InlineData(WillingnessStance.Unknown, WithdrawalState.Requested)]
    public void Read_PreservesTheAttributedDecisionAndIndependentWithdrawal(
        WillingnessStance stance, WithdrawalState withdrawal)
    {
        var subject = new Participant();
        var participant = new Participant();
        Participant[] participants = [participant];
        var context = new WillingnessContext<Participant>(subject, participants, Activity, Role, Conditions);
        var boundary = new WillingnessBoundaryKey("test.vocabulary", "limit");
        WillingnessBoundaryKey[] boundaries = [boundary];
        var source = new Source(WillingnessReading<Participant>.Available(context, stance, withdrawal, boundaries));
        participants[0] = new Participant();
        boundaries[0] = new WillingnessBoundaryKey("test.vocabulary", "other-limit");

        var result = WillingnessOperations.Read(source, context);

        Assert.Equal(WillingnessReadStatus.Current, result.Status);
        Assert.Same(source, result.Source);
        Assert.Same(context, result.RequestedContext);
        var decision = Assert.IsType<WillingnessDecision<Participant>>(result.Decision);
        Assert.Same(Provider, decision.Provider);
        Assert.Same(context, decision.Context);
        Assert.Same(subject, decision.Context.Subject);
        Assert.Same(participant, Assert.Single(decision.Context.Participants));
        Assert.Same(Activity, decision.Context.Activity);
        Assert.Same(Role, decision.Context.Role);
        Assert.Same(Conditions, decision.Context.ConditionToken);
        Assert.Same(boundary, Assert.Single(decision.Boundaries));
        Assert.Equal(stance, decision.Stance);
        Assert.Equal(withdrawal, decision.Withdrawal);
        Assert.Equal(1, source.ReadCalls);
    }

    [Fact]
    public void Read_MatchesEquivalentContextSnapshotsUsingReferenceMembership()
    {
        var subject = new Participant();
        var first = new Participant();
        var second = new Participant();
        var original = new WillingnessContext<Participant>(subject, [first, second], Activity, Role, Conditions);
        var current = new WillingnessContext<Participant>(
            subject, [second, first, first],
            new WillingnessActivityKey("TEST.VOCABULARY", "activity"),
            new WillingnessRoleKey("TEST.VOCABULARY", "role"),
            new ConditionToken("revision A"));
        var source = new Source(WillingnessReading<Participant>.Available(original, WillingnessStance.Accepted));

        var result = WillingnessOperations.Read(source, current);

        Assert.Equal(WillingnessReadStatus.Current, result.Status);
        Assert.Same(original, result.Decision?.Context);
        Assert.Same(current, result.RequestedContext);
    }

    [Theory]
    [InlineData("subject")]
    [InlineData("participant added")]
    [InlineData("participant removed")]
    [InlineData("participant replaced")]
    [InlineData("activity")]
    [InlineData("role")]
    [InlineData("role removed")]
    [InlineData("conditions")]
    [InlineData("conditions removed")]
    public void Read_PreservesTheOriginalDecisionWhenTheContextChanges(string change)
    {
        var subject = new Participant();
        var participant = new Participant();
        var original = new WillingnessContext<Participant>(subject, [participant], Activity, Role, Conditions);
        WillingnessContext<Participant> current = change switch
        {
            "subject" => new(new Participant(), [participant], Activity, Role, Conditions),
            "participant added" => new(subject, [participant, new Participant()], Activity, Role, Conditions),
            "participant removed" => new(subject, [], Activity, Role, Conditions),
            "participant replaced" => new(subject, [new Participant()], Activity, Role, Conditions),
            "activity" => new(subject, [participant], new("test.vocabulary", "other"), Role, Conditions),
            "role" => new(subject, [participant], Activity, new("test.vocabulary", "other"), Conditions),
            "role removed" => new(subject, [participant], Activity, null, Conditions),
            "conditions" => new(subject, [participant], Activity, Role, new("revision a")),
            "conditions removed" => new(subject, [participant], Activity, Role),
            _ => throw new ArgumentOutOfRangeException(nameof(change))
        };
        var source = new Source(WillingnessReading<Participant>.Available(
            original, WillingnessStance.Accepted, WithdrawalState.Requested));

        var result = WillingnessOperations.Read(source, current);

        Assert.Equal(WillingnessReadStatus.StaleContext, result.Status);
        Assert.Same(current, result.RequestedContext);
        var decision = Assert.IsType<WillingnessDecision<Participant>>(result.Decision);
        Assert.Same(original, decision.Context);
        Assert.Equal(WillingnessStance.Accepted, decision.Stance);
        Assert.Equal(WithdrawalState.Requested, decision.Withdrawal);
    }

    [Fact]
    public void Read_PrioritizesInvalidMetadataAndMissingIdentityOverUnavailableReadings()
    {
        var context = new WillingnessContext<Participant>(new Participant(), [], Activity);
        var invalid = new Source(WillingnessReading<Participant>.ProviderUnavailable,
            ContributionMetadata.Unavailable("load failed"));
        var unattributed = new Source(WillingnessReading<Participant>.SubjectUnavailable, new ContributionMetadata());

        var invalidResult = WillingnessOperations.Read(invalid, context);
        var unattributedResult = WillingnessOperations.Read(unattributed, context);

        Assert.Equal(WillingnessReadStatus.InvalidMetadata, invalidResult.Status);
        Assert.Equal(WillingnessReadStatus.MissingIdentity, unattributedResult.Status);
        Assert.Null(invalidResult.Decision);
        Assert.Null(unattributedResult.Decision);
        Assert.Equal(0, invalid.ReadCalls);
        Assert.Equal(0, unattributed.ReadCalls);
    }

    [Theory]
    [InlineData(WillingnessReadStatus.ProviderUnavailable)]
    [InlineData(WillingnessReadStatus.SubjectUnavailable)]
    public void Read_UnavailableSourceReturnsNoDecision(WillingnessReadStatus status)
    {
        var context = new WillingnessContext<Participant>(new Participant(), [], Activity);
        var reading = status == WillingnessReadStatus.ProviderUnavailable
            ? WillingnessReading<Participant>.ProviderUnavailable
            : WillingnessReading<Participant>.SubjectUnavailable;
        var source = new Source(reading);

        var result = WillingnessOperations.Read(source, context);

        Assert.Equal(status, result.Status);
        Assert.Null(result.Decision);
        Assert.Equal(1, source.ReadCalls);
    }

    [Fact]
    public void ReadScope_RetainsDistinctSourcesAndTheirConflictingDecisions()
    {
        var subject = new Participant();
        var context = new WillingnessContext<Participant>(subject, [], Activity, conditionToken: Conditions);
        var previous = new WillingnessContext<Participant>(subject, [], Activity);
        var otherProvider = new ContributionId("another.owner", "decision");
        var accepted = new Source(WillingnessReading<Participant>.Available(context, WillingnessStance.Accepted));
        var refused = new Source(WillingnessReading<Participant>.Available(context, WillingnessStance.Refused));
        var stale = new Source(WillingnessReading<Participant>.Available(previous, WillingnessStance.Bounded),
            Attributed(otherProvider));
        var unattributed = new Source(WillingnessReading<Participant>.ProviderUnavailable, new ContributionMetadata());
        var enumerations = 0;

        IEnumerable<Source> Candidates()
        {
            enumerations++;
            yield return accepted;
            yield return accepted;
            yield return refused;
            yield return stale;
            yield return unattributed;
        }

        var result = WillingnessOperations.Read(Candidates(), context);

        Assert.Equal(1, enumerations);
        Assert.Equal(ContributionLookupStatus.Ambiguous, result.Lookup.Status);
        Assert.Equal(4, result.Lookup.Matches.Count);
        Assert.Collection(result.Readings,
            read =>
            {
                Assert.Same(accepted, read.Source);
                Assert.Equal(WillingnessReadStatus.Current, read.Status);
                Assert.Same(Provider, read.Decision?.Provider);
                Assert.Equal(WillingnessStance.Accepted, read.Decision?.Stance);
            },
            read =>
            {
                Assert.Same(refused, read.Source);
                Assert.Equal(WillingnessReadStatus.Current, read.Status);
                Assert.Same(Provider, read.Decision?.Provider);
                Assert.Equal(WillingnessStance.Refused, read.Decision?.Stance);
            },
            read =>
            {
                Assert.Same(stale, read.Source);
                Assert.Equal(WillingnessReadStatus.StaleContext, read.Status);
                Assert.Same(otherProvider, read.Decision?.Provider);
                Assert.Same(previous, read.Decision?.Context);
            },
            read =>
            {
                Assert.Same(unattributed, read.Source);
                Assert.Equal(WillingnessReadStatus.MissingIdentity, read.Status);
                Assert.Null(read.Decision);
            });
        Assert.Equal(1, accepted.ReadCalls);
        Assert.Equal(1, accepted.MetadataReads);
        Assert.Equal(1, refused.ReadCalls);
        Assert.Equal(1, stale.ReadCalls);
        Assert.Equal(0, unattributed.ReadCalls);
    }

    [Fact]
    public void ReadScope_InvalidMetadataSuppressesAllReadsAndPreservesCandidates()
    {
        var context = new WillingnessContext<Participant>(new Participant(), [], Activity);
        var valid = new Source(WillingnessReading<Participant>.Available(context, WillingnessStance.Accepted));
        var invalid = new Source(WillingnessReading<Participant>.SubjectUnavailable,
            ContributionMetadata.Unavailable("load failed"));
        Source[] candidates = [valid, invalid, invalid];

        var result = WillingnessOperations.Read(candidates, context);

        Assert.Equal(ContributionLookupStatus.InvalidMetadata, result.Lookup.Status);
        Assert.Same(valid, Assert.Single(result.Lookup.Matches));
        Assert.Same(invalid, Assert.Single(result.Lookup.InvalidCandidates));
        Assert.Empty(result.Readings);
        Assert.Equal(0, valid.ReadCalls);
        Assert.Equal(0, invalid.ReadCalls);
        Assert.Equal(1, invalid.MetadataReads);
    }

    [Fact]
    public void ReadScope_EmptyScopeReturnsNoDecision()
    {
        var context = new WillingnessContext<Participant>(new Participant(), [], Activity);

        var result = WillingnessOperations.Read(Array.Empty<Source>(), context);

        Assert.Equal(ContributionLookupStatus.NotPresent, result.Lookup.Status);
        Assert.Empty(result.Readings);
    }

    [Fact]
    public void ContextAndReading_RejectNullEntriesAndUndefinedStates()
    {
        var subject = new Participant();
        var context = new WillingnessContext<Participant>(subject, [], Activity);

        Assert.Throws<ArgumentException>("participants", () =>
            new WillingnessContext<Participant>(subject, [null!], Activity));
        Assert.Throws<ArgumentException>("boundaries", () =>
            WillingnessReading<Participant>.Available(context, WillingnessStance.Bounded, boundaries: [null!]));
        Assert.Throws<ArgumentOutOfRangeException>("stance", () =>
            WillingnessReading<Participant>.Available(context, (WillingnessStance)99));
        Assert.Throws<ArgumentOutOfRangeException>("withdrawal", () =>
            WillingnessReading<Participant>.Available(context, WillingnessStance.Accepted, (WithdrawalState)99));
    }

    private static ContributionMetadata Attributed(ContributionId identity)
    {
        var metadata = new ContributionMetadata();
        metadata.AssignIdentity(identity);
        return metadata;
    }

    private sealed class Participant
    {
        public override bool Equals(object? obj) => throw new InvalidOperationException("Participant value equality was used.");
        public override int GetHashCode() => throw new InvalidOperationException("Participant value hashing was used.");
    }

    private sealed class Source(WillingnessReading<Participant> reading, ContributionMetadata? metadata = null)
        : IWillingnessContribution<Participant>
    {
        private readonly ContributionMetadata _metadata = metadata ?? Attributed(Provider);

        public int ReadCalls { get; private set; }
        public int MetadataReads { get; private set; }

        public ContributionMetadata Metadata
        {
            get
            {
                MetadataReads++;
                return _metadata;
            }
        }

        public WillingnessReading<Participant> Read()
        {
            ReadCalls++;
            return reading;
        }

        public override bool Equals(object? obj) => obj is Source;
        public override int GetHashCode() => 0;
    }
}
