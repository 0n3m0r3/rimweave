using RimWeave.Contributions;
using RimWeave.Presentation;
using Xunit;

namespace RimWeave.Tests.Presentation;

public sealed class PresentationDescriptorTests
{
    private static readonly ContributionId VariantId = new("Example.Visuals", "WideShot");
    private const string ActivityId = "example.work/HoistCrate";
    private const string PackId = "example.visuals/WorkshopPack";

    [Fact]
    public void DescribesMultipleRolesAndPlacementNeedsWithProviderAttribution()
    {
        var operatorRole = new PresentationRequirement("Operator", isRequired: true);
        var handler = new PresentationRequirement("Handler", isRequired: true);
        var spotter = new PresentationRequirement("Spotter", isRequired: false);
        var loadHook = new PresentationRequirement("Hoist/LoadHook", isRequired: true);
        var marker = new PresentationRequirement("Floor/Marker", isRequired: false);
        var platform = new PresentationRequirement("LoadingPlatform", isRequired: true);
        var signalFlag = new PresentationRequirement("SignalFlag", isRequired: false);

        var descriptor = new PresentationDescriptor(VariantId, ActivityId, PackId,
            roles: [operatorRole, handler, spotter],
            anchors: [loadHook, marker],
            supports: [platform],
            accessories: [signalFlag]);

        Assert.Equal(ActivityId, descriptor.ActivityId);
        Assert.Equal(PackId, descriptor.PackId);
        Assert.Equal(new ContributionId("example.visuals", "WideShot"), descriptor.Metadata.Identity);
        Assert.Same(descriptor.Metadata, ((IContribution)descriptor).Metadata);
        Assert.Null(descriptor.Metadata.ExclusiveResponsibility);
        Assert.Equal(new[] { operatorRole, handler, spotter }, descriptor.Roles);
        Assert.Equal(new[] { loadHook, marker }, descriptor.Anchors);
        Assert.Equal(platform, Assert.Single(descriptor.Supports));
        Assert.Equal(signalFlag, Assert.Single(descriptor.Accessories));
    }

    [Fact]
    public void MissingPlacementAndPackResourcesLeaveTheDeclarationAvailable()
    {
        var loadHook = new PresentationRequirement("Hoist/LoadHook", isRequired: true);
        var marker = new PresentationRequirement("Floor/Marker", isRequired: false);
        var signalFlag = new PresentationRequirement("SignalFlag", isRequired: true);
        var descriptor = new PresentationDescriptor(VariantId, ActivityId, PackId,
            anchors: [loadHook, marker], accessories: [signalFlag]);
        var availableAnchors = new HashSet<string>(StringComparer.Ordinal) { "Hoist/loadHook" };
        var availableAccessories = new HashSet<string>(StringComparer.Ordinal);

        Assert.Equal(loadHook, Assert.Single(descriptor.Anchors,
            anchor => anchor.IsRequired && !availableAnchors.Contains(anchor.Id)));
        Assert.Equal(signalFlag, Assert.Single(descriptor.Accessories,
            accessory => accessory.IsRequired && !availableAccessories.Contains(accessory.Id)));
        Assert.Equal(ActivityId, descriptor.ActivityId);
        Assert.Same(descriptor, Assert.Single(ContributionResolver.Resolve([descriptor], VariantId).Matches));
        Assert.Equal(ContributionLookupStatus.NotPresent,
            ContributionResolver.Resolve(Array.Empty<PresentationDescriptor>(), VariantId).Status);
    }

    [Fact]
    public void OmittedCollectionsDeclareNoImplicitNeeds()
    {
        var descriptor = new PresentationDescriptor(VariantId, ActivityId, PackId);

        Assert.Empty(descriptor.Roles);
        Assert.Empty(descriptor.Anchors);
        Assert.Empty(descriptor.Supports);
        Assert.Empty(descriptor.Accessories);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t")]
    [InlineData(" leading")]
    [InlineData("trailing ")]
    public void RejectsInvalidExternalIdentifiers(string? id)
    {
        Assert.Equal("activityId", Assert.ThrowsAny<ArgumentException>(() =>
            new PresentationDescriptor(VariantId, id!, PackId)).ParamName);
        Assert.Equal("packId", Assert.ThrowsAny<ArgumentException>(() =>
            new PresentationDescriptor(VariantId, ActivityId, id!)).ParamName);
        Assert.Equal("id", Assert.ThrowsAny<ArgumentException>(() =>
            new PresentationRequirement(id!, isRequired: true)).ParamName);
    }

    [Fact]
    public void RejectsMissingAttributionAndNullEntries()
    {
        Assert.Throws<ArgumentNullException>("identity", () => new PresentationDescriptor(null!, ActivityId, PackId));
        Assert.Throws<ArgumentException>("roles", () =>
            new PresentationDescriptor(VariantId, ActivityId, PackId, roles: [null!]));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RejectsConflictingDuplicatesWithinEachCategory(bool firstIsRequired)
    {
        PresentationRequirement[] entries = [new("Shared", firstIsRequired), new("Shared", !firstIsRequired)];

        Assert.Throws<ArgumentException>("roles", () =>
            new PresentationDescriptor(VariantId, ActivityId, PackId, roles: entries));
        Assert.Throws<ArgumentException>("anchors", () =>
            new PresentationDescriptor(VariantId, ActivityId, PackId, anchors: entries));
        Assert.Throws<ArgumentException>("supports", () =>
            new PresentationDescriptor(VariantId, ActivityId, PackId, supports: entries));
        Assert.Throws<ArgumentException>("accessories", () =>
            new PresentationDescriptor(VariantId, ActivityId, PackId, accessories: entries));
    }

    [Fact]
    public void KeepsFirstEqualEntryAndTreatsCaseAndCategoriesIndependently()
    {
        var anchor = new PresentationRequirement("Platform", isRequired: true);
        var otherAnchor = new PresentationRequirement("platform", isRequired: false);
        var support = new PresentationRequirement("Platform", isRequired: false);
        var descriptor = new PresentationDescriptor(VariantId, ActivityId, PackId,
            anchors: [anchor, otherAnchor, new("Platform", isRequired: true)],
            supports: [support]);

        Assert.Collection(descriptor.Anchors, item => Assert.Same(anchor, item), item => Assert.Same(otherAnchor, item));
        Assert.Same(support, Assert.Single(descriptor.Supports));
    }

    [Fact]
    public void CollectionsRemainStableAfterInputMutationAndForConcurrentReaders()
    {
        var first = new PresentationRequirement("First", isRequired: true);
        var second = new PresentationRequirement("Second", isRequired: false);
        var input = new List<PresentationRequirement> { first, second };
        var descriptor = new PresentationDescriptor(VariantId, ActivityId, PackId,
            roles: input, anchors: input, supports: input, accessories: input);
        input.Clear();

        var collections = new[] { descriptor.Roles, descriptor.Anchors, descriptor.Supports, descriptor.Accessories };
        foreach (var collection in collections)
            Assert.Throws<NotSupportedException>(() => ((IList<PresentationRequirement>)collection)[0] = second);

        Parallel.For(0, 16, _ =>
        {
            foreach (var collection in collections)
                Assert.Equal(new[] { first, second }, collection);
        });
    }

    [Fact]
    public void PacksCoexistAndDuplicateContributionsRemainAmbiguous()
    {
        var first = new PresentationDescriptor(VariantId, ActivityId, PackId);
        var otherId = new ContributionId("another.visuals", VariantId.LocalId);
        var other = new PresentationDescriptor(otherId, ActivityId, "another.visuals/WorkshopPack");
        var duplicate = new PresentationDescriptor(VariantId, ActivityId, PackId);
        PresentationDescriptor[] scope = [first, other, duplicate];

        Assert.Same(other, Assert.Single(ContributionResolver.Resolve(scope, otherId).Matches));
        var ambiguous = ContributionResolver.Resolve(scope, VariantId);
        Assert.Equal(ContributionLookupStatus.Ambiguous, ambiguous.Status);
        Assert.Equal(new[] { first, duplicate }, ambiguous.Matches);
    }
}
