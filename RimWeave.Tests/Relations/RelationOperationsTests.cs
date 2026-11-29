using RimWeave.Contributions;
using RimWeave.Relations;
using Xunit;

namespace RimWeave.Tests.Relations;

public sealed class RelationOperationsTests
{
    private static readonly RelationKey Sponsorship = new("example.links", "Sponsorship");
    private static readonly RelationKey Collaboration = new("example.links", "Collaboration");
    private static readonly RelationRoleKey Sponsor = new("example.roles", "Sponsor");
    private static readonly RelationRoleKey Recipient = new("example.roles", "Recipient");
    private static readonly ContributionId FirstProvider = new("example.first", "link");
    private static readonly ContributionId SecondProvider = new("example.second", "link");

    private readonly Participant _source = new("source");
    private readonly Participant _target = new("target");

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Read_PreservesDeclaredAttributionRolesAndOptionalMotivation(bool hasMotivation)
    {
        var motivation = hasMotivation ? new Assignment() : null;
        var relation = CreateRelation() with { ReadMotivation = () => motivation };

        var result = RelationOperations.Read(relation, _source, _target, Sponsorship);

        Assert.Equal(RelationReadStatus.Active, result.Status);
        Assert.NotNull(result.Value);
        Assert.Equal(FirstProvider, result.Value.Identity);
        Assert.Equal(Sponsorship, result.Value.Relation);
        Assert.Same(_source, result.Value.Source);
        Assert.Same(_target, result.Value.Target);
        Assert.Equal(Sponsor, result.Value.SourceRole);
        Assert.Equal(Recipient, result.Value.TargetRole);
        Assert.Same(motivation, result.Value.Motivation);
    }

    [Fact]
    public void Read_RequiresTheDeclaredKindAndOrderedParticipantReferences()
    {
        var relation = CreateRelation();
        var equalSource = _source with { };
        var equalTarget = _target with { };
        Assert.Equal(_source, equalSource);
        Assert.Equal(_target, equalTarget);

        Assert.Equal(RelationReadStatus.RelationMismatch,
            RelationOperations.Read(relation, _source, _target, Collaboration).Status);
        Assert.Equal(RelationReadStatus.ParticipantMismatch,
            RelationOperations.Read(relation, _target, _source, Sponsorship).Status);
        Assert.Equal(RelationReadStatus.ParticipantMismatch,
            RelationOperations.Read(relation, equalSource, _target, Sponsorship).Status);
        Assert.Equal(RelationReadStatus.ParticipantMismatch,
            RelationOperations.Read(relation, _source, equalTarget, Sponsorship).Status);

        var scoped = RelationOperations.Read(new[] { relation }, _source, equalTarget, Sponsorship);
        Assert.Equal(ContributionLookupStatus.NotPresent, scoped.Lookup.Status);
        Assert.Null(scoped.Value);
    }

    [Fact]
    public void ScopedRead_DistinguishesKindsAndDirectionsWithoutInferringAReverseLink()
    {
        var forward = CreateRelation();
        var otherKind = CreateRelation() with { Relation = Collaboration };
        var reverse = CreateRelation() with
        {
            Source = _target,
            SourceRole = Recipient,
            Target = _source,
            TargetRole = Sponsor
        };

        var absentReverse = RelationOperations.Read(new[] { forward, otherKind }, _target, _source, Sponsorship);
        Assert.Equal(ContributionLookupStatus.NotPresent, absentReverse.Lookup.Status);
        Assert.Null(absentReverse.Value);

        var candidates = new[] { reverse, otherKind, forward };
        var foundForward = RelationOperations.Read(candidates, _source, _target, Sponsorship);
        var foundOtherKind = RelationOperations.Read(candidates, _source, _target, Collaboration);
        var foundReverse = RelationOperations.Read(candidates, _target, _source, Sponsorship, FirstProvider);

        Assert.Same(forward, Assert.Single(foundForward.Lookup.Matches));
        Assert.Same(otherKind, Assert.Single(foundOtherKind.Lookup.Matches));
        Assert.Same(reverse, Assert.Single(foundReverse.Lookup.Matches));
        Assert.Equal(Recipient, foundReverse.Value?.SourceRole);
        Assert.Equal(Sponsor, foundReverse.Value?.TargetRole);
    }

    [Fact]
    public void ScopedRead_EnumeratesOnceAndDeduplicatesRepeatedReferences()
    {
        int enumerations = 0;
        var relation = CreateRelation();
        IEnumerable<ProviderRelation> Candidates()
        {
            Assert.Equal(1, ++enumerations);
            yield return relation;
            yield return relation;
        }

        var result = RelationOperations.Read(Candidates(), _source, _target, Sponsorship);

        Assert.Equal(1, enumerations);
        Assert.Equal(ContributionLookupStatus.Found, result.Lookup.Status);
        Assert.Same(relation, Assert.Single(result.Lookup.Matches));
        Assert.NotNull(result.Value);
    }

    [Fact]
    public void ScopedRead_KeepsDistinctInstancesEvenWhenProviderEqualitySaysTheyMatch()
    {
        var first = CreateRelation() with { ReadState = UnexpectedStateRead };
        var second = first with { };
        Assert.Equal(first, second);

        var result = RelationOperations.Read(new[] { first, second, first }, _source, _target, Sponsorship, FirstProvider);

        Assert.Equal(ContributionLookupStatus.Ambiguous, result.Lookup.Status);
        Assert.Collection(result.Lookup.Matches, match => Assert.Same(first, match), match => Assert.Same(second, match));
        Assert.Null(result.Reading);
        Assert.Null(result.Value);
    }

    [Fact]
    public void ScopedRead_CanSelectAnExplicitProviderWithoutReadingPeerState()
    {
        var first = CreateRelation() with { ReadState = UnexpectedStateRead };
        var second = CreateRelation(SecondProvider);
        var candidates = new[] { first, second };

        var ambiguous = RelationOperations.Read(candidates, _source, _target, Sponsorship);
        Assert.Equal(ContributionLookupStatus.Ambiguous, ambiguous.Lookup.Status);
        Assert.Null(ambiguous.Value);

        var selected = RelationOperations.Read(candidates, _source, _target, Sponsorship, SecondProvider);
        Assert.Same(second, Assert.Single(selected.Lookup.Matches));
        Assert.Equal(SecondProvider, selected.Value?.Identity);
    }

    [Fact]
    public void Read_ReportsUnreadableMetadataBeforeReadingProviderState()
    {
        var invalid = CreateRelation() with
        {
            Metadata = ContributionMetadata.Unavailable("Unsupported save data"),
            ReadState = UnexpectedStateRead
        };

        var result = RelationOperations.Read(invalid, _source, _target, Sponsorship);

        Assert.Equal(RelationReadStatus.InvalidMetadata, result.Status);
        Assert.Null(result.Value);
    }

    [Fact]
    public void ScopedRead_InvalidMetadataTakesPrecedenceEvenOutsideTheRequestedKindAndProvider()
    {
        var valid = CreateRelation() with { ReadState = UnexpectedStateRead };
        var invalid = CreateRelation(SecondProvider) with
        {
            Metadata = ContributionMetadata.Unavailable("Unsupported save data"),
            Relation = Collaboration,
            ReadState = UnexpectedStateRead
        };

        var result = RelationOperations.Read(new[] { valid, invalid, invalid }, _source, _target, Sponsorship, FirstProvider);

        Assert.Equal(ContributionLookupStatus.InvalidMetadata, result.Lookup.Status);
        Assert.Same(valid, Assert.Single(result.Lookup.Matches));
        Assert.Same(invalid, Assert.Single(result.Lookup.InvalidCandidates));
        Assert.Null(result.Reading);
        Assert.Null(result.Value);
    }

    [Fact]
    public void Read_ReportsMissingIdentityForAMatchingUnattributedRelation()
    {
        var unattributed = CreateRelation() with
        {
            Metadata = new ContributionMetadata(),
            ReadState = UnexpectedStateRead
        };

        var exact = RelationOperations.Read(unattributed, _source, _target, Sponsorship);
        var scoped = RelationOperations.Read(new[] { unattributed }, _source, _target, Sponsorship);

        Assert.Equal(RelationReadStatus.MissingIdentity, exact.Status);
        Assert.Equal(ContributionLookupStatus.Found, scoped.Lookup.Status);
        Assert.Equal(RelationReadStatus.MissingIdentity, scoped.Reading?.Status);
        Assert.Null(exact.Value);
        Assert.Null(scoped.Value);
    }

    [Theory]
    [InlineData(RelationState.Active, true, false, RelationReadStatus.ParticipantUnavailable)]
    [InlineData(RelationState.Active, false, true, RelationReadStatus.ParticipantUnavailable)]
    [InlineData(RelationState.ParticipantUnavailable, false, false, RelationReadStatus.ParticipantUnavailable)]
    [InlineData(RelationState.ProviderUnavailable, true, true, RelationReadStatus.ProviderUnavailable)]
    [InlineData(RelationState.Inactive, false, false, RelationReadStatus.Inactive)]
    public void Read_ReportsInactiveOrUnavailableLinksWithoutReadingMotivation(
        RelationState state, bool missingSource, bool missingTarget, RelationReadStatus expected)
    {
        var relation = CreateRelation() with
        {
            Source = missingSource ? null : _source,
            Target = missingTarget ? null : _target,
            ReadState = () => state,
            ReadMotivation = () => throw new InvalidOperationException("Motivation must not be read.")
        };

        var exact = RelationOperations.Read(relation, _source, _target, Sponsorship);
        var scoped = RelationOperations.Read(new[] { relation }, _source, _target, Sponsorship);

        Assert.Equal(expected, exact.Status);
        Assert.Equal(ContributionLookupStatus.Found, scoped.Lookup.Status);
        Assert.Equal(expected, scoped.Reading?.Status);
        Assert.Null(exact.Value);
        Assert.Null(scoped.Value);
    }

    [Fact]
    public void ScopedRead_AHeldMotivationDoesNotCreateOrActivateALink()
    {
        var heldAssignment = new Assignment();
        var holder = new Participant("holder") { HeldAssignment = heldAssignment };
        var inactive = CreateRelation() with
        {
            Source = holder,
            ReadState = () => RelationState.Inactive,
            ReadMotivation = () => heldAssignment
        };

        var empty = RelationOperations.Read(Array.Empty<ProviderRelation>(), holder, _target, Sponsorship);
        var declared = RelationOperations.Read(new[] { inactive }, holder, _target, Sponsorship);

        Assert.Equal(ContributionLookupStatus.NotPresent, empty.Lookup.Status);
        Assert.Null(empty.Value);
        Assert.Equal(RelationReadStatus.Inactive, declared.Reading?.Status);
        Assert.Null(declared.Value);
    }

    [Fact]
    public void Read_RejectsBrokenProviderContracts()
    {
        var relation = CreateRelation();

        Assert.Throws<InvalidOperationException>(() =>
            RelationOperations.Read(relation with { Metadata = null! }, _source, _target, Sponsorship));
        Assert.Throws<InvalidOperationException>(() =>
            RelationOperations.Read(relation with { Relation = null! }, _source, _target, Sponsorship));
        Assert.Throws<InvalidOperationException>(() =>
            RelationOperations.Read(relation with { ReadState = () => (RelationState)100 }, _source, _target, Sponsorship));
        Assert.Throws<InvalidOperationException>(() =>
            RelationOperations.Read(relation with { SourceRole = null! }, _source, _target, Sponsorship));
        Assert.Throws<InvalidOperationException>(() =>
            RelationOperations.Read(relation with { TargetRole = null! }, _source, _target, Sponsorship));
    }

    private ProviderRelation CreateRelation(ContributionId? identity = null)
    {
        var metadata = new ContributionMetadata();
        metadata.AssignIdentity(identity ?? FirstProvider);
        return new ProviderRelation
        {
            Metadata = metadata,
            Source = _source,
            Target = _target
        };
    }

    private static RelationState UnexpectedStateRead() => throw new InvalidOperationException("State must not be read.");

    private sealed record Participant(string Name)
    {
        public Assignment? HeldAssignment { get; init; }
    }

    private sealed class Assignment;

    private sealed record ProviderRelation : IDirectedRelation<Participant, Assignment>
    {
        public required ContributionMetadata Metadata { get; init; }
        public RelationKey Relation { get; init; } = Sponsorship;
        public Participant? Source { get; init; }
        public Participant? Target { get; init; }
        public RelationRoleKey SourceRole { get; init; } = Sponsor;
        public RelationRoleKey TargetRole { get; init; } = Recipient;
        public Func<RelationState> ReadState { get; init; } = () => RelationState.Active;
        public RelationState State => ReadState();
        public Func<Assignment?> ReadMotivation { get; init; } = () => null;
        public Assignment? Motivation => ReadMotivation();
    }
}
