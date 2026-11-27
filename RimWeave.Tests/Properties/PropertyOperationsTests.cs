using System.Collections;
using RimWeave.Contributions;
using RimWeave.Properties;
using Xunit;

namespace RimWeave.Tests.Properties;

public sealed class PropertyOperationsTests
{
    private static readonly PropertyKey LengthKey = new("example.body", "length");
    private static readonly PropertyKey WidthKey = new("example.body", "width");
    private static readonly PropertyKey FertilityKey = new("example.biology", "fertility-factor");
    private static readonly PropertyKey VisualScaleKey = new("example.render", "visual-scale");
    private static readonly PropertyKey BodySizeKey = new("example.native", "body-size");
    private static readonly PropertyKey HealthScaleKey = new("example.native", "health-scale");

    private static readonly MeasurementScale Centimeters = new("example.metric", "cm");
    private static readonly MeasurementScale RelativeTier = new("example.body", "tier");
    private static readonly MeasurementScale AlternateCentimeters = new("example.other-metric", "cm");
    private static readonly MeasurementScale Multiplier = new("example.native", "multiplier");
    private static readonly MeasurementScale SeverityScale = new("example.adapter", "severity-unit");

    private static readonly ContributionId ProviderA = new("example.mod-a", "body-length");
    private static readonly ContributionId ProviderB = new("example.mod-b", "body-length");
    private static readonly ContributionId AdapterId = new("example.adapter-mod", "severity-as-length");
    private static readonly ContributionOriginType AdapterOriginType = new("example.adapter-mod", "existing-value-view");

    [Fact]
    public void Read_ExtensionDeclaredPropertyStaysDistinctFromHealthAndVisualRepresentation()
    {
        var part = new BodyPartTarget(
            name: "LeftWing",
            texturePath: "Textures/Parts/SmallDamagedWing",
            currentHealth: 12.0d,
            maxHealth: 40.0d);
        var lengthSource = new ExtensionPartProperty(
            part, LengthKey, ProviderA, () => MeasuredPropertyReading.Available(18.5d, Centimeters));
        var visualSource = new ExtensionPartProperty(
            part, VisualScaleKey, new ContributionId("example.render", "wing-visual"),
            () => MeasuredPropertyReading.Available(0.6d, Multiplier));

        ScopedPropertyReadResult<ExtensionPartProperty, BodyPartTarget> result =
            PropertyOperations.Read(new[] { lengthSource, visualSource }, part, LengthKey);

        Assert.Equal(ContributionLookupStatus.Found, result.Lookup.Status);
        Assert.NotNull(result.Reading);
        Assert.Equal(PropertyReadStatus.Available, result.Reading.Status);
        Assert.Same(part, result.Reading.RequestedTarget);
        Assert.Same(part, result.Reading.ObservedTarget);
        Assert.Same(lengthSource, result.Reading.Source);
        Assert.Equal(LengthKey, result.Reading.RequestedProperty);
        Assert.NotNull(result.Value);
        Assert.Equal(LengthKey, result.Value.Property);
        Assert.Equal(Centimeters, result.Value.Scale);
        Assert.Equal(18.5d, result.Value.Value);
        Assert.Equal(ProviderA, result.Value.Provider);

        Assert.Equal(1, lengthSource.ReadCount);
        Assert.Equal(0, visualSource.ReadCount);
        Assert.Equal(12.0d, part.CurrentHealth);
        Assert.Equal(40.0d, part.MaxHealth);
        Assert.Equal("Textures/Parts/SmallDamagedWing", part.TexturePath);
    }

    [Fact]
    public void Read_ReadOnlyAdapterDocumentsExistingValueWithoutMutatingOwnerStorageOrOtherReaders()
    {
        var record = new ProprietaryEffectRecord(rawSeverity: 0.75f, label: "LegacyEffect");
        var adapter = new ExistingValueAdapter(record, LengthKey, SeverityScale, AdapterId);

        PropertyReadResult<ProprietaryEffectRecord> first = PropertyOperations.Read(adapter, record, LengthKey);
        PropertyReadResult<ProprietaryEffectRecord> second = PropertyOperations.Read(adapter, record, LengthKey);

        Assert.Equal(PropertyReadStatus.Available, first.Status);
        Assert.Equal(PropertyReadStatus.Available, second.Status);
        Assert.NotNull(first.Value);
        Assert.Equal(0.75d, first.Value.Value);
        Assert.Equal(SeverityScale, first.Value.Scale);
        Assert.Equal(AdapterId, first.Value.Provider);
        Assert.Equal(AdapterOriginType, adapter.Metadata.Origin?.Type);
        Assert.Equal(0.75f, record.RawSeverity);
        Assert.Equal(0, record.MutationCount);

        // Another game system still reads the raw proprietary value unchanged.
        float independentSystemObservation = record.RawSeverity;
        Assert.Equal(0.75f, independentSystemObservation);

        // Mutating proprietary storage later leaves previously retained observations immutable.
        record.SetRawSeverity(1.25f);
        PropertyReadResult<ProprietaryEffectRecord> afterMutation = PropertyOperations.Read(adapter, record, LengthKey);

        Assert.Equal(0.75d, first.Value.Value);
        Assert.Equal(PropertyReadStatus.Available, afterMutation.Status);
        Assert.NotNull(afterMutation.Value);
        Assert.Equal(1.25d, afterMutation.Value.Value);
    }

    [Fact]
    public void Read_UnknownPropertyRemainsUnknownRegardlessOfTargetNameOrTexture()
    {
        var suggestivePart = new BodyPartTarget(
            name: "FertileLargeOrgan",
            texturePath: "Textures/Anatomy/FertileLargeOrgan_North",
            currentHealth: 30.0d,
            maxHealth: 30.0d);
        var visualOnly = new ExtensionPartProperty(
            suggestivePart, VisualScaleKey, new ContributionId("example.render", "visual"),
            () => MeasuredPropertyReading.Available(2.0d, Multiplier));

        ScopedPropertyReadResult<ExtensionPartProperty, BodyPartTarget> emptyScope =
            PropertyOperations.Read(Array.Empty<ExtensionPartProperty>(), suggestivePart, FertilityKey);
        ScopedPropertyReadResult<ExtensionPartProperty, BodyPartTarget> unrelatedScope =
            PropertyOperations.Read(new[] { visualOnly }, suggestivePart, FertilityKey);

        Assert.Equal(ContributionLookupStatus.NotPresent, emptyScope.Lookup.Status);
        Assert.Null(emptyScope.Reading);
        Assert.Null(emptyScope.Value);

        Assert.Equal(ContributionLookupStatus.NotPresent, unrelatedScope.Lookup.Status);
        Assert.Null(unrelatedScope.Reading);
        Assert.Null(unrelatedScope.Value);
        Assert.Equal(0, visualOnly.ReadCount);
    }

    [Fact]
    public void Read_ExplicitUnknownReadingReturnsUnknownWithNullValue()
    {
        var part = new BodyPartTarget("Part", "Textures/Part", 20.0d, 20.0d);
        var source = new ExtensionPartProperty(
            part, FertilityKey, ProviderA, () => MeasuredPropertyReading.Unknown);

        PropertyReadResult<BodyPartTarget> result = PropertyOperations.Read(source, part, FertilityKey);

        Assert.Equal(PropertyReadStatus.Unknown, result.Status);
        Assert.Null(result.Value);
        Assert.Same(part, result.ObservedTarget);
        Assert.Equal(1, source.ReadCount);
    }

    [Fact]
    public void Compare_OrdersValuesWithMatchingPropertyAndScaleEvenAcrossDifferentProviders()
    {
        var smaller = new MeasuredPropertyValue(LengthKey, Centimeters, 12.0d, ProviderA);
        var equalFromOtherProvider = new MeasuredPropertyValue(LengthKey, Centimeters, 12.0d, ProviderB);
        var larger = new MeasuredPropertyValue(LengthKey, Centimeters, 15.5d, ProviderB);

        PropertyComparisonResult less = PropertyOperations.Compare(smaller, larger);
        PropertyComparisonResult equal = PropertyOperations.Compare(smaller, equalFromOtherProvider);
        PropertyComparisonResult greater = PropertyOperations.Compare(larger, smaller);

        Assert.Equal(PropertyComparisonStatus.LessThan, less.Status);
        Assert.True(less.IsComparable);
        Assert.Equal(-1, less.Ordering);
        Assert.Same(smaller, less.Left);
        Assert.Same(larger, less.Right);

        Assert.Equal(PropertyComparisonStatus.Equal, equal.Status);
        Assert.True(equal.IsComparable);
        Assert.Equal(0, equal.Ordering);
        Assert.NotEqual(smaller, equalFromOtherProvider);

        Assert.Equal(PropertyComparisonStatus.GreaterThan, greater.Status);
        Assert.True(greater.IsComparable);
        Assert.Equal(1, greater.Ordering);
    }

    [Fact]
    public void Compare_RefusesIncompatibleScalesWithoutSilentConversion()
    {
        var inCentimeters = new MeasuredPropertyValue(LengthKey, Centimeters, 15.0d, ProviderA);
        var inTiers = new MeasuredPropertyValue(LengthKey, RelativeTier, 3.0d, ProviderB);
        var inOtherNamespaceCm = new MeasuredPropertyValue(LengthKey, AlternateCentimeters, 15.0d, ProviderB);

        PropertyComparisonResult differentLocal = PropertyOperations.Compare(inCentimeters, inTiers);
        PropertyComparisonResult differentNamespace = PropertyOperations.Compare(inCentimeters, inOtherNamespaceCm);

        Assert.Equal(PropertyComparisonStatus.IncompatibleScale, differentLocal.Status);
        Assert.False(differentLocal.IsComparable);
        Assert.Null(differentLocal.Ordering);
        Assert.Same(inCentimeters, differentLocal.Left);
        Assert.Same(inTiers, differentLocal.Right);

        Assert.Equal(PropertyComparisonStatus.IncompatibleScale, differentNamespace.Status);
        Assert.False(differentNamespace.IsComparable);
        Assert.Null(differentNamespace.Ordering);
    }

    [Fact]
    public void Compare_RefusesDifferentPropertiesEvenWhenScaleMatchesAndPrioritizesPropertyMismatch()
    {
        var bodySize = new MeasuredPropertyValue(BodySizeKey, Multiplier, 1.5d, ProviderA);
        var healthScale = new MeasuredPropertyValue(HealthScaleKey, Multiplier, 1.5d, ProviderB);
        var widthInTiers = new MeasuredPropertyValue(WidthKey, RelativeTier, 2.0d, ProviderB);

        PropertyComparisonResult sameScaleDifferentProperty = PropertyOperations.Compare(bodySize, healthScale);
        PropertyComparisonResult bothDifferent = PropertyOperations.Compare(bodySize, widthInTiers);

        Assert.Equal(PropertyComparisonStatus.IncompatibleProperty, sameScaleDifferentProperty.Status);
        Assert.False(sameScaleDifferentProperty.IsComparable);
        Assert.Null(sameScaleDifferentProperty.Ordering);

        Assert.Equal(PropertyComparisonStatus.IncompatibleProperty, bothDifferent.Status);
        Assert.False(bothDifferent.IsComparable);
        Assert.Null(bothDifferent.Ordering);
    }

    [Fact]
    public void Compare_RejectsNullArguments()
    {
        var valid = new MeasuredPropertyValue(LengthKey, Centimeters, 10.0d, ProviderA);

        Assert.Throws<ArgumentNullException>(() => PropertyOperations.Compare(null!, valid));
        Assert.Throws<ArgumentNullException>(() => PropertyOperations.Compare(valid, null!));
    }

    [Fact]
    public void Read_InvalidMetadataStopsBeforeReadingPropertyTargetOrValue()
    {
        var part = new BodyPartTarget("Part", "Textures/Part", 10.0d, 10.0d);
        var corrupted = new InstrumentedProperty<BodyPartTarget>(
            ContributionMetadata.Unavailable("Saved metadata could not be read."),
            property: null,
            target: part,
            read: () => MeasuredPropertyReading.Available(5.0d, Centimeters));

        PropertyReadResult<BodyPartTarget> result = PropertyOperations.Read(corrupted, part, LengthKey);

        Assert.Equal(PropertyReadStatus.InvalidMetadata, result.Status);
        Assert.Null(result.Value);
        Assert.Null(result.ObservedTarget);
        Assert.Equal(0, corrupted.PropertyReadCount);
        Assert.Equal(0, corrupted.TargetReadCount);
        Assert.Equal(0, corrupted.ReadCount);
    }

    [Fact]
    public void Read_PropertyMismatchStopsBeforeIdentityTargetOrValueChecks()
    {
        var part = new BodyPartTarget("Part", "Textures/Part", 10.0d, 10.0d);
        var unattributedOtherProperty = new InstrumentedProperty<BodyPartTarget>(
            new ContributionMetadata(),
            property: WidthKey,
            target: new BodyPartTarget("Other", "Textures/Other", 10.0d, 10.0d),
            read: () => MeasuredPropertyReading.Available(5.0d, Centimeters));

        PropertyReadResult<BodyPartTarget> result = PropertyOperations.Read(unattributedOtherProperty, part, LengthKey);

        Assert.Equal(PropertyReadStatus.PropertyMismatch, result.Status);
        Assert.Null(result.Value);
        Assert.Null(result.ObservedTarget);
        Assert.Equal(1, unattributedOtherProperty.PropertyReadCount);
        Assert.Equal(0, unattributedOtherProperty.TargetReadCount);
        Assert.Equal(0, unattributedOtherProperty.ReadCount);
    }

    [Fact]
    public void Read_MissingIdentityStopsBeforeReadingTargetOrValue()
    {
        var part = new BodyPartTarget("Part", "Textures/Part", 10.0d, 10.0d);
        var unattributed = new InstrumentedProperty<BodyPartTarget>(
            new ContributionMetadata(),
            property: LengthKey,
            target: part,
            read: () => MeasuredPropertyReading.Available(5.0d, Centimeters));

        PropertyReadResult<BodyPartTarget> result = PropertyOperations.Read(unattributed, part, LengthKey);

        Assert.Equal(PropertyReadStatus.MissingIdentity, result.Status);
        Assert.Null(result.Value);
        Assert.Null(result.ObservedTarget);
        Assert.Equal(0, unattributed.TargetReadCount);
        Assert.Equal(0, unattributed.ReadCount);
    }

    [Fact]
    public void Read_TargetMismatchUsesReferenceIdentityWithoutCallingProviderEqualsOrRead()
    {
        var requestedTarget = new ValueEqualTarget("same-label");
        var distinctEqualTarget = new ValueEqualTarget("same-label");
        var metadata = new ContributionMetadata();
        metadata.AssignIdentity(ProviderA);
        var source = new InstrumentedProperty<ValueEqualTarget>(
            metadata,
            property: LengthKey,
            target: distinctEqualTarget,
            read: () => MeasuredPropertyReading.Available(5.0d, Centimeters));

        PropertyReadResult<ValueEqualTarget> result = PropertyOperations.Read(source, requestedTarget, LengthKey);

        Assert.Equal(PropertyReadStatus.TargetMismatch, result.Status);
        Assert.Null(result.Value);
        Assert.Same(distinctEqualTarget, result.ObservedTarget);
        Assert.Equal(0, source.ReadCount);
        Assert.Equal(0, requestedTarget.EqualsCalls);
        Assert.Equal(0, distinctEqualTarget.EqualsCalls);
    }

    [Fact]
    public void Read_DetachedTargetAllowsProviderUnavailableButRefusesAvailableOrUnknownValues()
    {
        var part = new BodyPartTarget("Part", "Textures/Part", 10.0d, 10.0d);

        var providerGone = new ExtensionPartProperty(
            null, LengthKey, ProviderA, () => MeasuredPropertyReading.ProviderUnavailable);
        var targetGone = new ExtensionPartProperty(
            null, LengthKey, ProviderA, () => MeasuredPropertyReading.TargetUnavailable);
        var faultyAvailable = new ExtensionPartProperty(
            null, LengthKey, ProviderA, () => MeasuredPropertyReading.Available(42.0d, Centimeters));
        var detachedUnknown = new ExtensionPartProperty(
            null, LengthKey, ProviderA, () => MeasuredPropertyReading.Unknown);

        PropertyReadResult<BodyPartTarget> providerResult = PropertyOperations.Read(providerGone, part, LengthKey);
        PropertyReadResult<BodyPartTarget> targetResult = PropertyOperations.Read(targetGone, part, LengthKey);
        PropertyReadResult<BodyPartTarget> availableResult = PropertyOperations.Read(faultyAvailable, part, LengthKey);
        PropertyReadResult<BodyPartTarget> unknownResult = PropertyOperations.Read(detachedUnknown, part, LengthKey);

        Assert.Equal(PropertyReadStatus.ProviderUnavailable, providerResult.Status);
        Assert.Null(providerResult.Value);
        Assert.Null(providerResult.ObservedTarget);

        Assert.Equal(PropertyReadStatus.TargetUnavailable, targetResult.Status);
        Assert.Null(targetResult.Value);
        Assert.Null(targetResult.ObservedTarget);

        Assert.Equal(PropertyReadStatus.TargetUnavailable, availableResult.Status);
        Assert.Null(availableResult.Value);
        Assert.Null(availableResult.ObservedTarget);

        Assert.Equal(PropertyReadStatus.TargetUnavailable, unknownResult.Status);
        Assert.Null(unknownResult.Value);
        Assert.Null(unknownResult.ObservedTarget);
    }

    [Fact]
    public void Read_BoundTargetPreservesObservedTargetOnTargetOrProviderUnavailable()
    {
        var part = new BodyPartTarget("Part", "Textures/Part", 10.0d, 10.0d);
        var targetUnavailable = new ExtensionPartProperty(
            part, LengthKey, ProviderA, () => MeasuredPropertyReading.TargetUnavailable);
        var providerUnavailable = new ExtensionPartProperty(
            part, LengthKey, ProviderA, () => MeasuredPropertyReading.ProviderUnavailable);

        PropertyReadResult<BodyPartTarget> targetResult = PropertyOperations.Read(targetUnavailable, part, LengthKey);
        PropertyReadResult<BodyPartTarget> providerResult = PropertyOperations.Read(providerUnavailable, part, LengthKey);

        Assert.Equal(PropertyReadStatus.TargetUnavailable, targetResult.Status);
        Assert.Null(targetResult.Value);
        Assert.Same(part, targetResult.ObservedTarget);

        Assert.Equal(PropertyReadStatus.ProviderUnavailable, providerResult.Status);
        Assert.Null(providerResult.Value);
        Assert.Same(part, providerResult.ObservedTarget);
    }

    [Fact]
    public void Read_ThrowsForNullArgumentsAndBrokenSourceContractsAndPropagatesProviderExceptions()
    {
        var part = new BodyPartTarget("Part", "Textures/Part", 10.0d, 10.0d);
        var valid = new ExtensionPartProperty(
            part, LengthKey, ProviderA, () => MeasuredPropertyReading.Available(1.0d, Centimeters));

        Assert.Throws<ArgumentNullException>(() => PropertyOperations.Read<BodyPartTarget>((IMeasuredProperty<BodyPartTarget>)null!, part, LengthKey));
        Assert.Throws<ArgumentNullException>(() => PropertyOperations.Read(valid, null!, LengthKey));
        Assert.Throws<ArgumentNullException>(() => PropertyOperations.Read(valid, part, null!));

        var nullMetadata = new InstrumentedProperty<BodyPartTarget>(null, LengthKey, part, () => MeasuredPropertyReading.Unknown);
        var metadata = new ContributionMetadata();
        metadata.AssignIdentity(ProviderA);
        var nullProperty = new InstrumentedProperty<BodyPartTarget>(metadata, null, part, () => MeasuredPropertyReading.Unknown);
        var nullReading = new InstrumentedProperty<BodyPartTarget>(metadata, LengthKey, part, () => null!);
        var throwingSource = new InstrumentedProperty<BodyPartTarget>(
            metadata, LengthKey, part, () => throw new InvalidDataException("provider boom"));

        Assert.Throws<InvalidOperationException>(() => PropertyOperations.Read(nullMetadata, part, LengthKey));
        Assert.Throws<InvalidOperationException>(() => PropertyOperations.Read(nullProperty, part, LengthKey));
        Assert.Throws<InvalidOperationException>(() => PropertyOperations.Read(nullReading, part, LengthKey));

        var propagated = Assert.Throws<InvalidDataException>(() => PropertyOperations.Read(throwingSource, part, LengthKey));
        Assert.Equal("provider boom", propagated.Message);
    }

    [Fact]
    public void ScopedRead_EnumeratesOnceAndDeduplicatesRepeatedReferences()
    {
        var part = new BodyPartTarget("Part", "Textures/Part", 10.0d, 10.0d);
        var source = new ExtensionPartProperty(
            part, LengthKey, ProviderA, () => MeasuredPropertyReading.Available(9.5d, Centimeters));
        var sequence = new SinglePassSequence<ExtensionPartProperty>(new[] { source, source });

        ScopedPropertyReadResult<ExtensionPartProperty, BodyPartTarget> result =
            PropertyOperations.Read(sequence, part, LengthKey);

        Assert.Equal(1, sequence.EnumerationCount);
        Assert.Equal(ContributionLookupStatus.Found, result.Lookup.Status);
        Assert.Single(result.Lookup.Matches);
        Assert.Same(source, result.Lookup.Matches[0]);
        Assert.NotNull(result.Reading);
        Assert.Equal(PropertyReadStatus.Available, result.Reading.Status);
        Assert.Equal(9.5d, result.Value?.Value);
        Assert.Equal(1, source.ReadCount);
    }

    [Fact]
    public void ScopedRead_MultipleProvidersForSamePropertyAreAmbiguousRegardlessOfOrder()
    {
        var part = new BodyPartTarget("Part", "Textures/Part", 10.0d, 10.0d);
        var first = new ExtensionPartProperty(
            part, LengthKey, ProviderA, () => MeasuredPropertyReading.Available(10.0d, Centimeters));
        var second = new ExtensionPartProperty(
            part, LengthKey, ProviderB, () => MeasuredPropertyReading.Available(2.0d, RelativeTier));

        ScopedPropertyReadResult<ExtensionPartProperty, BodyPartTarget> forward =
            PropertyOperations.Read(new[] { first, second }, part, LengthKey);
        ScopedPropertyReadResult<ExtensionPartProperty, BodyPartTarget> reverse =
            PropertyOperations.Read(new[] { second, first }, part, LengthKey);

        Assert.Equal(ContributionLookupStatus.Ambiguous, forward.Lookup.Status);
        Assert.Equal(2, forward.Lookup.Matches.Count);
        Assert.Null(forward.Reading);
        Assert.Null(forward.Value);

        Assert.Equal(ContributionLookupStatus.Ambiguous, reverse.Lookup.Status);
        Assert.Equal(2, reverse.Lookup.Matches.Count);
        Assert.Null(reverse.Reading);
        Assert.Null(reverse.Value);

        Assert.Equal(0, first.ReadCount);
        Assert.Equal(0, second.ReadCount);
    }

    [Fact]
    public void ScopedRead_WithContributionIdDisambiguatesWithoutReadingPeerProviders()
    {
        var part = new BodyPartTarget("Part", "Textures/Part", 10.0d, 10.0d);
        var first = new ExtensionPartProperty(
            part, LengthKey, ProviderA, () => MeasuredPropertyReading.Available(10.0d, Centimeters));
        var second = new ExtensionPartProperty(
            part, LengthKey, ProviderB, () => MeasuredPropertyReading.Available(2.0d, RelativeTier));

        ScopedPropertyReadResult<ExtensionPartProperty, BodyPartTarget> result =
            PropertyOperations.Read(new[] { first, second }, part, LengthKey, ProviderB);

        Assert.Equal(ContributionLookupStatus.Found, result.Lookup.Status);
        Assert.NotNull(result.Reading);
        Assert.Equal(PropertyReadStatus.Available, result.Reading.Status);
        Assert.Equal(2.0d, result.Value?.Value);
        Assert.Equal(RelativeTier, result.Value?.Scale);
        Assert.Equal(ProviderB, result.Value?.Provider);
        Assert.Equal(0, first.ReadCount);
        Assert.Equal(1, second.ReadCount);
    }

    [Fact]
    public void ScopedRead_WithContributionIdDoesNotInvokeProvidersWhenNotPresentOrAmbiguous()
    {
        var part = new BodyPartTarget("Part", "Textures/Part", 10.0d, 10.0d);
        var firstA = new ExtensionPartProperty(
            part, LengthKey, ProviderA, () => MeasuredPropertyReading.Available(10.0d, Centimeters));
        var secondA = new ExtensionPartProperty(
            part, LengthKey, ProviderA, () => MeasuredPropertyReading.Available(12.0d, Centimeters));

        ScopedPropertyReadResult<ExtensionPartProperty, BodyPartTarget> missing =
            PropertyOperations.Read(new[] { firstA }, part, LengthKey, ProviderB);
        ScopedPropertyReadResult<ExtensionPartProperty, BodyPartTarget> ambiguous =
            PropertyOperations.Read(new[] { firstA, secondA }, part, LengthKey, ProviderA);

        Assert.Equal(ContributionLookupStatus.NotPresent, missing.Lookup.Status);
        Assert.Null(missing.Reading);
        Assert.Null(missing.Value);

        Assert.Equal(ContributionLookupStatus.Ambiguous, ambiguous.Lookup.Status);
        Assert.Equal(2, ambiguous.Lookup.Matches.Count);
        Assert.Null(ambiguous.Reading);
        Assert.Null(ambiguous.Value);

        Assert.Equal(0, firstA.ReadCount);
        Assert.Equal(0, secondA.ReadCount);
    }

    [Fact]
    public void ScopedRead_WithContributionIdReportsPropertyMismatchWhenSelectedContributionDeclaresDifferentProperty()
    {
        var part = new BodyPartTarget("Part", "Textures/Part", 10.0d, 10.0d);
        var widthSource = new ExtensionPartProperty(
            part, WidthKey, ProviderA, () => MeasuredPropertyReading.Available(4.0d, Centimeters));

        ScopedPropertyReadResult<ExtensionPartProperty, BodyPartTarget> result =
            PropertyOperations.Read(new[] { widthSource }, part, LengthKey, ProviderA);

        Assert.Equal(ContributionLookupStatus.Found, result.Lookup.Status);
        Assert.NotNull(result.Reading);
        Assert.Equal(PropertyReadStatus.PropertyMismatch, result.Reading.Status);
        Assert.Null(result.Value);
        Assert.Equal(0, widthSource.ReadCount);
    }

    [Fact]
    public void ScopedRead_ReportsTargetMismatchWithoutCallingReadWhenMatchedSourceTargetsAnotherInstance()
    {
        var requestedPart = new BodyPartTarget("LeftHand", "Textures/Hand", 10.0d, 10.0d);
        var otherPart = new BodyPartTarget("RightHand", "Textures/Hand", 10.0d, 10.0d);
        var wrongTargetSource = new ExtensionPartProperty(
            otherPart, LengthKey, ProviderA, () => MeasuredPropertyReading.Available(8.0d, Centimeters));

        ScopedPropertyReadResult<ExtensionPartProperty, BodyPartTarget> result =
            PropertyOperations.Read(new[] { wrongTargetSource }, requestedPart, LengthKey);

        Assert.Equal(ContributionLookupStatus.Found, result.Lookup.Status);
        Assert.NotNull(result.Reading);
        Assert.Equal(PropertyReadStatus.TargetMismatch, result.Reading.Status);
        Assert.Same(otherPart, result.Reading.ObservedTarget);
        Assert.Null(result.Value);
        Assert.Equal(0, wrongTargetSource.ReadCount);
    }

    [Fact]
    public void ScopedRead_UnreadableMetadataAnywhereInScopeTakesPrecedenceWithoutReadingAnySource()
    {
        var part = new BodyPartTarget("Part", "Textures/Part", 10.0d, 10.0d);
        var valid = new ExtensionPartProperty(
            part, LengthKey, ProviderA, () => MeasuredPropertyReading.Available(10.0d, Centimeters));
        var corrupted = new InstrumentedProperty<BodyPartTarget>(
            ContributionMetadata.Unavailable("Corrupt save"),
            property: null,
            target: part,
            read: () => MeasuredPropertyReading.Available(1.0d, Centimeters));
        var scope = new IMeasuredProperty<BodyPartTarget>[] { valid, corrupted };

        ScopedPropertyReadResult<IMeasuredProperty<BodyPartTarget>, BodyPartTarget> byProperty =
            PropertyOperations.Read(scope, part, LengthKey);
        ScopedPropertyReadResult<IMeasuredProperty<BodyPartTarget>, BodyPartTarget> byId =
            PropertyOperations.Read(scope, part, LengthKey, ProviderA);

        Assert.Equal(ContributionLookupStatus.InvalidMetadata, byProperty.Lookup.Status);
        Assert.Null(byProperty.Reading);
        Assert.Null(byProperty.Value);
        Assert.Single(byProperty.Lookup.InvalidCandidates);
        Assert.Same(corrupted, byProperty.Lookup.InvalidCandidates[0]);

        Assert.Equal(ContributionLookupStatus.InvalidMetadata, byId.Lookup.Status);
        Assert.Null(byId.Reading);
        Assert.Null(byId.Value);

        Assert.Equal(0, valid.ReadCount);
        Assert.Equal(0, corrupted.PropertyReadCount);
        Assert.Equal(0, corrupted.ReadCount);
    }

    [Fact]
    public void ScopedRead_ThrowsWhenReadableCandidateExposesNullPropertyKey()
    {
        var part = new BodyPartTarget("Part", "Textures/Part", 10.0d, 10.0d);
        var metadata = new ContributionMetadata();
        metadata.AssignIdentity(ProviderA);
        var nullProperty = new InstrumentedProperty<BodyPartTarget>(
            metadata, property: null, target: part, read: () => MeasuredPropertyReading.Unknown);

        Assert.Throws<InvalidOperationException>(() =>
            PropertyOperations.Read(new[] { nullProperty }, part, LengthKey));
    }

    [Fact]
    public void ScopedRead_UnattributedUnrelatedSourceDoesNotPoisonRequestedProperty()
    {
        var part = new BodyPartTarget("Part", "Textures/Part", 10.0d, 10.0d);
        var unattributedUnrelated = new InstrumentedProperty<BodyPartTarget>(
            new ContributionMetadata(),
            property: WidthKey,
            target: part,
            read: () => MeasuredPropertyReading.Available(3.0d, Centimeters));
        var validLength = new ExtensionPartProperty(
            part, LengthKey, ProviderA, () => MeasuredPropertyReading.Available(11.0d, Centimeters));
        var scope = new IMeasuredProperty<BodyPartTarget>[] { unattributedUnrelated, validLength };

        ScopedPropertyReadResult<IMeasuredProperty<BodyPartTarget>, BodyPartTarget> result =
            PropertyOperations.Read(scope, part, LengthKey);

        Assert.Equal(ContributionLookupStatus.Found, result.Lookup.Status);
        Assert.NotNull(result.Reading);
        Assert.Equal(PropertyReadStatus.Available, result.Reading.Status);
        Assert.Equal(11.0d, result.Value?.Value);
        Assert.Equal(0, unattributedUnrelated.ReadCount);
        Assert.Equal(1, validLength.ReadCount);
    }

    [Fact]
    public void ScopedRead_UnattributedMatchingSourceReturnsMissingIdentityWithoutCallingRead()
    {
        var part = new BodyPartTarget("Part", "Textures/Part", 10.0d, 10.0d);
        var unattributedMatch = new InstrumentedProperty<BodyPartTarget>(
            new ContributionMetadata(),
            property: LengthKey,
            target: part,
            read: () => MeasuredPropertyReading.Available(11.0d, Centimeters));

        ScopedPropertyReadResult<InstrumentedProperty<BodyPartTarget>, BodyPartTarget> result =
            PropertyOperations.Read(new[] { unattributedMatch }, part, LengthKey);

        Assert.Equal(ContributionLookupStatus.Found, result.Lookup.Status);
        Assert.NotNull(result.Reading);
        Assert.Equal(PropertyReadStatus.MissingIdentity, result.Reading.Status);
        Assert.Null(result.Value);
        Assert.Equal(0, unattributedMatch.ReadCount);
    }

    [Fact]
    public void ScopedRead_RejectsNullArgumentsAndNullCandidates()
    {
        var part = new BodyPartTarget("Part", "Textures/Part", 10.0d, 10.0d);
        ExtensionPartProperty[] empty = [];

        Assert.Throws<ArgumentNullException>(() => PropertyOperations.Read<ExtensionPartProperty, BodyPartTarget>(null!, part, LengthKey));
        Assert.Throws<ArgumentNullException>(() => PropertyOperations.Read<ExtensionPartProperty, BodyPartTarget>(empty, null!, LengthKey));
        Assert.Throws<ArgumentNullException>(() => PropertyOperations.Read(empty, part, null!));

        Assert.Throws<ArgumentNullException>(() => PropertyOperations.Read<ExtensionPartProperty, BodyPartTarget>(null!, part, LengthKey, ProviderA));
        Assert.Throws<ArgumentNullException>(() => PropertyOperations.Read<ExtensionPartProperty, BodyPartTarget>(empty, null!, LengthKey, ProviderA));
        Assert.Throws<ArgumentNullException>(() => PropertyOperations.Read(empty, part, null!, ProviderA));
        Assert.Throws<ArgumentNullException>(() => PropertyOperations.Read(empty, part, LengthKey, null!));

        var withNull = new ExtensionPartProperty[] { null! };
        Assert.Throws<ArgumentException>(() => PropertyOperations.Read(withNull, part, LengthKey));
        Assert.Throws<ArgumentException>(() => PropertyOperations.Read(withNull, part, LengthKey, ProviderA));
    }

    private sealed class BodyPartTarget(string name, string texturePath, double currentHealth, double maxHealth)
    {
        public string Name { get; } = name;
        public string TexturePath { get; } = texturePath;
        public double CurrentHealth { get; } = currentHealth;
        public double MaxHealth { get; } = maxHealth;
    }

    private sealed class ExtensionPartProperty : IMeasuredProperty<BodyPartTarget>
    {
        private readonly Func<MeasuredPropertyReading> _read;

        public ContributionMetadata Metadata { get; }
        public PropertyKey Property { get; }
        public BodyPartTarget? Target { get; }
        public int ReadCount { get; private set; }

        public ExtensionPartProperty(
            BodyPartTarget? target,
            PropertyKey property,
            ContributionId identity,
            Func<MeasuredPropertyReading> read)
        {
            Metadata = new ContributionMetadata();
            Metadata.AssignIdentity(identity);
            Target = target;
            Property = property;
            _read = read;
        }

        public MeasuredPropertyReading Read()
        {
            ReadCount++;
            return _read();
        }
    }

    private sealed class ProprietaryEffectRecord(float rawSeverity, string label)
    {
        public float RawSeverity { get; private set; } = rawSeverity;
        public string Label { get; } = label;
        public int MutationCount { get; private set; }

        public void SetRawSeverity(float value)
        {
            RawSeverity = value;
            MutationCount++;
        }
    }

    private sealed class ExistingValueAdapter : IMeasuredProperty<ProprietaryEffectRecord>
    {
        private readonly MeasurementScale _scale;

        public ContributionMetadata Metadata { get; }
        public PropertyKey Property { get; }
        public ProprietaryEffectRecord? Target { get; }

        public ExistingValueAdapter(
            ProprietaryEffectRecord record,
            PropertyKey property,
            MeasurementScale scale,
            ContributionId adapterId)
        {
            Target = record;
            Property = property;
            _scale = scale;
            Metadata = new ContributionMetadata();
            Metadata.AssignIdentity(adapterId);
            Metadata.DescribeOrigin(new ContributionOrigin(AdapterOriginType, sourceReference: record.Label));
        }

        public MeasuredPropertyReading Read() =>
            Target is null
                ? MeasuredPropertyReading.TargetUnavailable
                : MeasuredPropertyReading.Available(Target.RawSeverity, _scale);
    }

    private sealed class ValueEqualTarget(string label)
    {
        public string Label { get; } = label;
        public int EqualsCalls { get; private set; }

        public override bool Equals(object? obj)
        {
            EqualsCalls++;
            return obj is ValueEqualTarget other && Label == other.Label;
        }

        public override int GetHashCode() => Label.GetHashCode(StringComparison.Ordinal);
    }

    private sealed class InstrumentedProperty<TTarget> : IMeasuredProperty<TTarget>
        where TTarget : class
    {
        private readonly ContributionMetadata? _metadata;
        private readonly PropertyKey? _property;
        private readonly TTarget? _target;
        private readonly Func<MeasuredPropertyReading> _read;

        public int PropertyReadCount { get; private set; }
        public int TargetReadCount { get; private set; }
        public int ReadCount { get; private set; }

        public InstrumentedProperty(
            ContributionMetadata? metadata,
            PropertyKey? property,
            TTarget? target,
            Func<MeasuredPropertyReading> read)
        {
            _metadata = metadata;
            _property = property;
            _target = target;
            _read = read;
        }

        public ContributionMetadata Metadata => _metadata!;

        public PropertyKey Property
        {
            get
            {
                PropertyReadCount++;
                return _property!;
            }
        }

        public TTarget? Target
        {
            get
            {
                TargetReadCount++;
                return _target;
            }
        }

        public MeasuredPropertyReading Read()
        {
            ReadCount++;
            return _read();
        }
    }

    private sealed class SinglePassSequence<T>(IEnumerable<T> items) : IEnumerable<T>
    {
        public int EnumerationCount { get; private set; }

        public IEnumerator<T> GetEnumerator()
        {
            EnumerationCount++;
            if (EnumerationCount > 1)
                throw new InvalidOperationException("Candidates must be enumerated only once.");
            return items.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
