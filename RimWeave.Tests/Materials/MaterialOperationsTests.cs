using System.Collections;
using RimWeave.Contributions;
using RimWeave.Materials;
using RimWeave.Properties;
using Xunit;

namespace RimWeave.Tests.Materials;

public class MaterialOperationsTests
{
    private static readonly MaterialKey Resin = new("extension", "Resin");
    private static readonly MaterialKey Nectar = new("extension", "Nectar");
    private static readonly MeasurementScale Grams = new("extension", "Grams");
    private static readonly ContributionId Provider = new("extension", "StorageAdapter");
    private static readonly ContributionId Peer = new("peer", "StorageAdapter");

    [Fact]
    public void Read_SnapshotsAnExistingContainerPassivelyWithExplicitProvenance()
    {
        var container = new Container("Nutritious Nectar", "Textures/Nectar") { Amount = 2.5d };
        MaterialProvenance origins = MaterialProvenance.Multiple("lot:A", "lot:B");
        var description = new Description(
            Metadata(Provider), Resin, container,
            () => MaterialReading.Available(new MaterialQuantity(Resin, Grams, container.Amount), origins));

        MaterialReadResult<Container> first = MaterialOperations.Read(description, container, Resin);
        Assert.Equal(2.5d, container.Amount);
        container.Amount = 4d;
        MaterialReadResult<Container> second = MaterialOperations.Read(description, container, Resin);

        Assert.Equal(MaterialReadStatus.Available, first.Status);
        Assert.Equal(Resin, first.Quantity?.Material);
        Assert.Equal(Grams, first.Quantity?.Scale);
        Assert.Equal(2.5d, first.Quantity?.Value);
        Assert.Equal(4d, second.Quantity?.Value);
        Assert.Same(container, first.RequestedSource);
        Assert.Same(container, first.ObservedSource);
        Assert.Same(description, first.Description);
        Assert.Same(origins, first.Provenance);
        Assert.Equal(Provider, first.Provider);
        Assert.Equal(2, description.ReadCount);
    }

    [Fact]
    public void Read_AllowsSourceFreeDescriptionWithUnknownProvenance()
    {
        var description = new Description(Metadata(Provider), Nectar, null, () => Available(Nectar, 0d));

        MaterialReadResult<Container> result = MaterialOperations.Read(description, null, Nectar);

        Assert.Equal(MaterialReadStatus.Available, result.Status);
        Assert.Null(result.RequestedSource);
        Assert.Null(result.ObservedSource);
        Assert.Equal(0d, result.Quantity?.Value);
        Assert.Same(MaterialProvenance.Unknown, result.Provenance);
        Assert.Equal(Provider, result.Provider);
    }

    [Fact]
    public void Read_ValidatesMetadataMaterialIdentityAndReferenceBeforeInvokingProvider()
    {
        var requested = new Container("Storage", "Textures/Storage");
        var equalButDistinct = new Container("Storage", "Textures/Storage");
        Assert.Equal(requested, equalButDistinct);

        var corrupt = new Description(ContributionMetadata.Unavailable("Unreadable"), null!, requested, UnexpectedRead);
        var otherMaterial = new Description(new ContributionMetadata(), Nectar, requested, UnexpectedRead);
        var unattributed = new Description(new ContributionMetadata(), Resin, requested, UnexpectedRead);
        var otherSource = new Description(Metadata(Provider), Resin, equalButDistinct, UnexpectedRead);

        AssertFailed(MaterialReadStatus.InvalidMetadata, MaterialOperations.Read(corrupt, requested, Resin));
        AssertFailed(MaterialReadStatus.MaterialMismatch, MaterialOperations.Read(otherMaterial, requested, Resin));
        AssertFailed(MaterialReadStatus.MissingIdentity, MaterialOperations.Read(unattributed, requested, Resin));

        MaterialReadResult<Container> mismatch = MaterialOperations.Read(otherSource, requested, Resin);
        AssertFailed(MaterialReadStatus.SourceMismatch, mismatch);
        Assert.Same(equalButDistinct, mismatch.ObservedSource);
    }

    [Fact]
    public void Read_RejectsAnObservationForADifferentMaterial()
    {
        var description = new Description(Metadata(Provider), Resin, null, () => Available(Nectar, 7d));

        AssertFailed(MaterialReadStatus.MaterialMismatch, MaterialOperations.Read(description, null, Resin));
        Assert.Equal(1, description.ReadCount);
    }

    [Fact]
    public void Read_PropagatesUnavailabilityAndRequiresAnExpectedSource()
    {
        var container = new Container("Storage", "Textures/Storage");
        var detached = new Description(Metadata(Provider), Resin, null, () => Available(Resin, 7d));
        var sourceUnavailable = new Description(Metadata(Provider), Resin, container, () => MaterialReading.SourceUnavailable);
        var sourceFreeUnavailable = new Description(Metadata(Provider), Resin, null, () => MaterialReading.SourceUnavailable);
        var providerUnavailable = new Description(Metadata(Provider), Resin, null, () => MaterialReading.ProviderUnavailable);

        AssertFailed(MaterialReadStatus.SourceUnavailable, MaterialOperations.Read(detached, container, Resin));
        AssertFailed(MaterialReadStatus.SourceUnavailable, MaterialOperations.Read(sourceUnavailable, container, Resin));
        AssertFailed(MaterialReadStatus.SourceUnavailable, MaterialOperations.Read(sourceFreeUnavailable, null, Resin));
        AssertFailed(MaterialReadStatus.ProviderUnavailable, MaterialOperations.Read(providerUnavailable, container, Resin));
    }

    [Fact]
    public void Read_PropagatesProviderExceptionsAndRejectsNullReadings()
    {
        var error = new InvalidDataException("Provider failure");
        var throwing = new Description(Metadata(Provider), Resin, null, () => throw error);
        var nullReading = new Description(Metadata(Provider), Resin, null, () => null!);

        Assert.Same(error, Assert.Throws<InvalidDataException>(() => MaterialOperations.Read(throwing, null, Resin)));
        Assert.Throws<InvalidOperationException>(() => MaterialOperations.Read(nullReading, null, Resin));
    }

    [Fact]
    public void ScopedRead_EnumeratesOnceAndCountsRepeatedReferencesOnce()
    {
        var container = new Container("Storage", "Textures/Storage");
        var selected = new Description(Metadata(Provider), Resin, container, () => Available(Resin, 4d));
        var unrelated = new Description(new ContributionMetadata(), Nectar, container, UnexpectedRead);
        var scope = new SinglePassSequence<Description>([selected, unrelated, selected]);

        ScopedMaterialReadResult<Description, Container> result = MaterialOperations.Read(scope, container, Resin);

        Assert.Equal(ContributionLookupStatus.Found, result.Lookup.Status);
        Assert.Same(selected, Assert.Single(result.Lookup.Matches));
        Assert.Equal(MaterialReadStatus.Available, result.Reading?.Status);
        Assert.Equal(4d, result.Reading?.Quantity?.Value);
        Assert.Equal(1, selected.ReadCount);
    }

    [Fact]
    public void ScopedRead_LeavesAmbiguousAndMissingMatchesUnreadAndCanResolveByIdentity()
    {
        var container = new Container("Storage", "Textures/Storage");
        var first = new Description(Metadata(Provider), Resin, container, UnexpectedRead);
        var second = new Description(Metadata(Peer), Resin, container, () => Available(Resin, 9d));
        var duplicateProvider = new Description(Metadata(Provider), Resin, container, UnexpectedRead);
        Description[] candidates = [first, second];

        var ambiguous = MaterialOperations.Read(candidates, container, Resin);
        var ambiguousIdentity = MaterialOperations.Read(new[] { first, duplicateProvider }, container, Resin, Provider);
        var missing = MaterialOperations.Read(candidates, container, Nectar);
        var selected = MaterialOperations.Read(candidates, container, Resin, Peer);
        var wrongMaterial = MaterialOperations.Read(candidates, container, Nectar, Provider);

        Assert.Equal(ContributionLookupStatus.Ambiguous, ambiguous.Lookup.Status);
        Assert.Null(ambiguous.Reading);
        Assert.Equal(ContributionLookupStatus.Ambiguous, ambiguousIdentity.Lookup.Status);
        Assert.Null(ambiguousIdentity.Reading);
        Assert.Equal(ContributionLookupStatus.NotPresent, missing.Lookup.Status);
        Assert.Null(missing.Reading);
        Assert.Equal(ContributionLookupStatus.Found, selected.Lookup.Status);
        Assert.Equal(Peer, selected.Reading?.Provider);
        Assert.Equal(9d, selected.Reading?.Quantity?.Value);
        Assert.Equal(1, second.ReadCount);
        Assert.Equal(ContributionLookupStatus.Found, wrongMaterial.Lookup.Status);
        Assert.Equal(MaterialReadStatus.MaterialMismatch, wrongMaterial.Reading?.Status);
    }

    [Fact]
    public void ScopedRead_ReportsInvalidMetadataAnywhereInScopeBeforeInvokingProvider()
    {
        var container = new Container("Storage", "Textures/Storage");
        var valid = new Description(Metadata(Provider), Resin, container, UnexpectedRead);
        var corrupt = new Description(ContributionMetadata.Unavailable("Unreadable"), null!, null, UnexpectedRead);
        Description[] candidates = [valid, corrupt];

        var byMaterial = MaterialOperations.Read(candidates, container, Resin);
        var byIdentity = MaterialOperations.Read(candidates, container, Resin, Provider);

        Assert.Equal(ContributionLookupStatus.InvalidMetadata, byMaterial.Lookup.Status);
        Assert.Same(corrupt, Assert.Single(byMaterial.Lookup.InvalidCandidates));
        Assert.Null(byMaterial.Reading);
        Assert.Equal(ContributionLookupStatus.InvalidMetadata, byIdentity.Lookup.Status);
        Assert.Null(byIdentity.Reading);
    }

    private static void AssertFailed(MaterialReadStatus expected, MaterialReadResult<Container> result)
    {
        Assert.Equal(expected, result.Status);
        Assert.Null(result.Quantity);
        Assert.Null(result.Provenance);
        Assert.Null(result.Provider);
    }

    private static ContributionMetadata Metadata(ContributionId identity)
    {
        var metadata = new ContributionMetadata();
        metadata.AssignIdentity(identity);
        return metadata;
    }

    private static MaterialReading Available(MaterialKey material, double value) =>
        MaterialReading.Available(new MaterialQuantity(material, Grams, value));

    private static MaterialReading UnexpectedRead() =>
        throw new InvalidOperationException("The provider should not have been read.");

    private sealed record Container(string Label, string Texture)
    {
        public double Amount { get; set; }
    }

    private sealed class Description(
        ContributionMetadata metadata, MaterialKey material, Container? source, Func<MaterialReading> read)
        : IMaterialDescription<Container>
    {
        public ContributionMetadata Metadata { get; } = metadata;
        public MaterialKey Material { get; } = material;
        public Container? Source { get; } = source;
        public int ReadCount { get; private set; }

        public MaterialReading Read()
        {
            ReadCount++;
            return read();
        }
    }

    private sealed class SinglePassSequence<T>(IEnumerable<T> items) : IEnumerable<T>
    {
        private bool _enumerated;

        public IEnumerator<T> GetEnumerator()
        {
            if (_enumerated)
                throw new InvalidOperationException("The scope must be enumerated once.");

            _enumerated = true;
            return items.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
