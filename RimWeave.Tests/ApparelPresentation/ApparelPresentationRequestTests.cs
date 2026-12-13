using RimWeave.ApparelPresentation;
using RimWeave.Contributions;
using Xunit;

namespace RimWeave.Tests.ApparelPresentation;

public sealed class ApparelPresentationRequestTests
{
    private static readonly ContributionId Identity = new("Example.Outfitter", "HideSash");

    [Fact]
    public void Constructor_RetainsAttributionAndOpaqueKeys()
    {
        var request = new ApparelPresentationRequest(Identity, "Fitting-1", "Pawn-1", "Sash-1", "Hide");

        Assert.Same(Identity, request.Identity);
        Assert.Equal("example.outfitter", request.Identity.OwnerId);
        Assert.Equal("HideSash", request.Identity.LocalId);
        Assert.Equal("Fitting-1", request.ActivityId);
        Assert.Equal("Pawn-1", request.WearerId);
        Assert.Equal("Sash-1", request.ApparelId);
        Assert.Equal("Hide", request.EffectId);
    }

    [Fact]
    public void Constructor_RequiresAttribution()
    {
        Assert.Equal("identity", Assert.Throws<ArgumentNullException>(() =>
            new ApparelPresentationRequest(null!, "Fitting-1", "Pawn-1", "Sash-1", "Hide")).ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(" leading")]
    [InlineData("trailing ")]
    public void Constructor_RejectsInvalidKeys(string? invalidKey)
    {
        Assert.Equal("activityId", Assert.ThrowsAny<ArgumentException>(() =>
            new ApparelPresentationRequest(Identity, invalidKey!, "Pawn-1", "Sash-1", "Hide")).ParamName);
        Assert.Equal("wearerId", Assert.ThrowsAny<ArgumentException>(() =>
            new ApparelPresentationRequest(Identity, "Fitting-1", invalidKey!, "Sash-1", "Hide")).ParamName);
        Assert.Equal("apparelId", Assert.ThrowsAny<ArgumentException>(() =>
            new ApparelPresentationRequest(Identity, "Fitting-1", "Pawn-1", invalidKey!, "Hide")).ParamName);
        Assert.Equal("effectId", Assert.ThrowsAny<ArgumentException>(() =>
            new ApparelPresentationRequest(Identity, "Fitting-1", "Pawn-1", "Sash-1", invalidKey!)).ParamName);
    }
}
