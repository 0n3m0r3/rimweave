using RimWeave.Contributions;
using RimWeave.Equipment;
using Xunit;

namespace RimWeave.Tests.Equipment.Contracts;

public sealed class EquipmentOperationsTests
{
    private static readonly EquipmentActionKey Remove = new("example.actions", "remove");
    private static readonly EquipmentActionKey Activate = new("example.actions", "activate");
    private static readonly ContributionId FirstId = new("example.first", "device");
    private static readonly ContributionId SecondId = new("example.second", "device");

    [Fact]
    public void Read_ObservesOnlyTheDeclaredActionWithoutChangingTheTargetOrProvider()
    {
        var target = new Target("device");
        var source = new Source(target, Remove, EquipmentActionState.ActionRestricted, FirstId);
        var origin = new ContributionOrigin(new ContributionOriginType("example.equipment", "worn"), "gear-12");
        source.Metadata.DescribeOrigin(origin);

        var restricted = EquipmentOperations.Read(source, target, Remove);
        var unrelated = EquipmentOperations.Read(source, target, Activate);
        var absent = EquipmentOperations.Read(new[] { source }, target, Activate);

        Assert.Equal(EquipmentReadStatus.ActionRestricted, restricted.Status);
        Assert.Same(source, restricted.Source);
        Assert.Same(target, restricted.RequestedTarget);
        Assert.Same(target, restricted.ObservedTarget);
        Assert.Equal(Remove, restricted.RequestedAction);
        Assert.Equal(FirstId, restricted.Identity);
        Assert.Equal(origin, restricted.Origin);
        Assert.Equal(EquipmentReadStatus.ActionMismatch, unrelated.Status);
        Assert.Equal(ContributionLookupStatus.NotPresent, absent.Lookup.Status);
        Assert.Empty(absent.Readings);
        Assert.Equal(1, source.StateReads);
        Assert.Equal(FirstId, source.Metadata.Identity);
        Assert.Same(origin, source.Metadata.Origin);
        Assert.False(target.HasNativeCapability);
    }

    [Fact]
    public void ScopedRead_ReportsCompetingContributionsIndividuallyAndLeavingOneOutDoesNotAffectItsPeer()
    {
        var target = new Target("device");
        var provider = new Source(target, Activate, EquipmentActionState.CapabilityProvided, FirstId);
        var restrictor = new Source(target, Activate, EquipmentActionState.ActionRestricted, SecondId);
        var unrelated = new Source(target, Remove, EquipmentActionState.ActionRestricted, FirstId);

        var both = EquipmentOperations.Read(new[] { provider, unrelated, restrictor }, target, Activate);
        var remaining = EquipmentOperations.Read(new[] { restrictor }, target, Activate);

        Assert.Equal(ContributionLookupStatus.Ambiguous, both.Lookup.Status);
        Assert.Collection(both.Readings,
            reading =>
            {
                Assert.Same(provider, reading.Source);
                Assert.Equal(FirstId, reading.Identity);
                Assert.Equal(EquipmentReadStatus.CapabilityProvided, reading.Status);
            },
            reading =>
            {
                Assert.Same(restrictor, reading.Source);
                Assert.Equal(SecondId, reading.Identity);
                Assert.Equal(EquipmentReadStatus.ActionRestricted, reading.Status);
            });
        Assert.Equal(ContributionLookupStatus.Found, remaining.Lookup.Status);
        Assert.Same(restrictor, Assert.Single(remaining.Readings).Source);
        Assert.Equal(EquipmentReadStatus.ActionRestricted, remaining.Readings[0].Status);
        Assert.Equal(0, unrelated.TargetReads);
        Assert.Equal(1, provider.StateReads);
        Assert.Equal(2, restrictor.StateReads);
        Assert.False(target.HasNativeCapability);
    }

    [Fact]
    public void ScopedRead_EnumeratesOnceAndDeduplicatesByReferenceEvenWithIdenticalAttribution()
    {
        var target = new Target("device");
        var first = new Source(target, Activate, EquipmentActionState.Neutral, FirstId);
        var second = new Source(target, Activate, EquipmentActionState.Neutral, FirstId);
        int enumerations = 0;

        IEnumerable<Source> Candidates()
        {
            enumerations++;
            yield return second;
            yield return first;
            yield return second;
            yield return first;
        }

        var result = EquipmentOperations.Read(Candidates(), target, Activate);

        Assert.Equal(1, enumerations);
        Assert.Equal(ContributionLookupStatus.Ambiguous, result.Lookup.Status);
        Assert.Collection(result.Lookup.Matches, source => Assert.Same(second, source), source => Assert.Same(first, source));
        Assert.Collection(result.Readings, reading => Assert.Same(second, reading.Source), reading => Assert.Same(first, reading.Source));
        Assert.All(result.Readings, reading => Assert.Equal(EquipmentReadStatus.Neutral, reading.Status));
        Assert.Equal((1, 1, 1, 1), first.ReadCounts);
        Assert.Equal((1, 1, 1, 1), second.ReadCounts);
    }

    [Fact]
    public void ScopedRead_UnreadableMetadataAnywherePreventsStateReadsAndPreservesDiagnostics()
    {
        var target = new Target("device");
        var valid = new Source(target, Remove, EquipmentActionState.ActionRestricted, FirstId);
        var invalid = new Source(target, Activate, EquipmentActionState.ActionRestricted)
        {
            SavedMetadata = ContributionMetadata.Unavailable("unreadable")
        };

        var result = EquipmentOperations.Read(new[] { valid, invalid, invalid }, target, Remove);

        Assert.Equal(ContributionLookupStatus.InvalidMetadata, result.Lookup.Status);
        Assert.Same(invalid, Assert.Single(result.Lookup.InvalidCandidates));
        Assert.Same(valid, Assert.Single(result.Lookup.Matches));
        Assert.Empty(result.Readings);
        Assert.Equal((1, 0, 0, 0), invalid.ReadCounts);
        Assert.Equal((1, 1, 0, 0), valid.ReadCounts);
        Assert.Equal(EquipmentReadStatus.InvalidMetadata, EquipmentOperations.Read(invalid, target, Remove).Status);
        Assert.Equal((2, 0, 0, 0), invalid.ReadCounts);
    }

    [Fact]
    public void Read_MissingAttributionAndWrongTargetPreventStateReads()
    {
        var requested = new Target("device");
        var differentInstance = new Target("device");
        var unattributed = new Source(requested, Remove, EquipmentActionState.ActionRestricted);
        var wrongTarget = new Source(differentInstance, Remove, EquipmentActionState.ActionRestricted, FirstId);

        Assert.Equal(requested, differentInstance);
        var unattributedRead = EquipmentOperations.Read(unattributed, requested, Remove);
        var wrongTargetRead = EquipmentOperations.Read(wrongTarget, requested, Remove);

        Assert.Equal(EquipmentReadStatus.MissingIdentity, unattributedRead.Status);
        Assert.Null(unattributedRead.Identity);
        Assert.Equal((1, 1, 0, 0), unattributed.ReadCounts);
        Assert.Equal(EquipmentReadStatus.TargetMismatch, wrongTargetRead.Status);
        Assert.Same(differentInstance, wrongTargetRead.ObservedTarget);
        Assert.Equal((1, 1, 1, 0), wrongTarget.ReadCounts);

        var scoped = EquipmentOperations.Read(new[] { unattributed, wrongTarget }, requested, Remove);
        Assert.Collection(scoped.Readings,
            reading => Assert.Equal(EquipmentReadStatus.MissingIdentity, reading.Status),
            reading => Assert.Equal(EquipmentReadStatus.TargetMismatch, reading.Status));
        Assert.Equal(0, unattributed.StateReads);
        Assert.Equal(0, wrongTarget.StateReads);
    }

    [Theory]
    [InlineData(EquipmentActionState.CapabilityProvided, true, EquipmentReadStatus.CapabilityProvided)]
    [InlineData(EquipmentActionState.Neutral, true, EquipmentReadStatus.Neutral)]
    [InlineData(EquipmentActionState.Neutral, false, EquipmentReadStatus.TargetUnavailable)]
    [InlineData(EquipmentActionState.CapabilityProvided, false, EquipmentReadStatus.TargetUnavailable)]
    [InlineData(EquipmentActionState.ActionRestricted, false, EquipmentReadStatus.TargetUnavailable)]
    [InlineData(EquipmentActionState.TargetUnavailable, true, EquipmentReadStatus.TargetUnavailable)]
    [InlineData(EquipmentActionState.ProviderUnavailable, true, EquipmentReadStatus.ProviderUnavailable)]
    [InlineData(EquipmentActionState.ProviderUnavailable, false, EquipmentReadStatus.ProviderUnavailable)]
    public void Read_ReportsTheObservedStateAndRequiresATargetForAnActiveContribution(
        EquipmentActionState state, bool attached, EquipmentReadStatus expected)
    {
        var target = new Target("device");
        var source = new Source(attached ? target : null, Activate, state, FirstId);

        var exact = EquipmentOperations.Read(source, target, Activate);
        var scoped = EquipmentOperations.Read(new[] { source }, target, Activate);

        Assert.Equal(expected, exact.Status);
        Assert.Same(attached ? target : null, exact.ObservedTarget);
        Assert.Equal(expected, Assert.Single(scoped.Readings).Status);
    }

    [Fact]
    public void Read_RejectsNullArgumentsAndMalformedContributions()
    {
        var target = new Target("device");
        var valid = new Source(target, Remove, EquipmentActionState.Neutral, FirstId);
        var nullMetadata = new Source(target, Remove, EquipmentActionState.Neutral) { SavedMetadata = null! };
        var nullAction = new Source(target, null!, EquipmentActionState.Neutral, FirstId);
        var invalidState = new Source(target, Remove, (EquipmentActionState)100, FirstId);

        Assert.Throws<ArgumentNullException>(() => EquipmentOperations.Read<Target>(null!, target, Remove));
        Assert.Throws<ArgumentNullException>(() => EquipmentOperations.Read(valid, null!, Remove));
        Assert.Throws<ArgumentNullException>(() => EquipmentOperations.Read(valid, target, null!));
        Assert.Throws<ArgumentNullException>(() => EquipmentOperations.Read<Source, Target>(null!, target, Remove));
        Assert.Throws<ArgumentNullException>(() => EquipmentOperations.Read<Source, Target>(new[] { valid }, null!, Remove));
        Assert.Throws<ArgumentNullException>(() => EquipmentOperations.Read(new[] { valid }, target, null!));
        Assert.Throws<ArgumentException>(() => EquipmentOperations.Read(new[] { valid, null! }, target, Remove));
        Assert.Throws<InvalidOperationException>(() => EquipmentOperations.Read(nullMetadata, target, Remove));
        Assert.Throws<InvalidOperationException>(() => EquipmentOperations.Read(new[] { nullMetadata }, target, Remove));
        Assert.Throws<InvalidOperationException>(() => EquipmentOperations.Read(nullAction, target, Remove));
        Assert.Throws<InvalidOperationException>(() => EquipmentOperations.Read(new[] { nullAction }, target, Remove));
        Assert.Throws<InvalidOperationException>(() => EquipmentOperations.Read(invalidState, target, Remove));
        Assert.Throws<InvalidOperationException>(() => EquipmentOperations.Read(new[] { invalidState }, target, Remove));
    }

    private sealed record Target(string Name)
    {
        public bool HasNativeCapability { get; set; }
    }

    private sealed class Source : IEquipmentActionContribution<Target>
    {
        private readonly Target? _target;
        private readonly EquipmentActionKey _action;
        private readonly EquipmentActionState _state;
        private int _metadataReads;
        private int _actionReads;

        public int TargetReads { get; private set; }
        public int StateReads { get; private set; }
        public ContributionMetadata SavedMetadata { get; init; } = new();
        public (int Metadata, int Action, int Target, int State) ReadCounts =>
            (_metadataReads, _actionReads, TargetReads, StateReads);

        public Source(Target? target, EquipmentActionKey action, EquipmentActionState state, ContributionId? id = null)
        {
            _target = target;
            _action = action;
            _state = state;
            if (id is not null)
                SavedMetadata.AssignIdentity(id);
        }

        public ContributionMetadata Metadata
        {
            get
            {
                _metadataReads++;
                return SavedMetadata;
            }
        }

        public EquipmentActionKey Action
        {
            get
            {
                _actionReads++;
                return _action;
            }
        }

        public Target? Target
        {
            get
            {
                TargetReads++;
                return _target;
            }
        }

        public EquipmentActionState Read()
        {
            StateReads++;
            return _state;
        }

        public override bool Equals(object? obj) => throw new InvalidOperationException("Use reference identity.");
        public override int GetHashCode() => throw new InvalidOperationException("Use reference identity.");
    }
}
