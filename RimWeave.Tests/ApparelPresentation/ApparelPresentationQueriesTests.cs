using RimWeave.ApparelPresentation;
using RimWeave.Contributions;
using Xunit;

namespace RimWeave.Tests.ApparelPresentation;

public sealed class ApparelPresentationQueriesTests
{
    private static readonly ContributionId Outfitter = new("example.outfitter", "sash");
    private static readonly ContributionId Tailor = new("example.tailor", "sash");

    [Fact]
    public void SelectForActivity_IsolatesEndAndInterruptionCleanup()
    {
        var ending = new ApparelPresentationRequest(Outfitter, "Fitting-1", "Pawn-1", "Sash-1", "Hide");
        var alsoEnding = new ApparelPresentationRequest(
            new ContributionId(Outfitter.OwnerId, "gloves"), "Fitting-1", "Pawn-2", "Gloves-1", "Hide");
        var interrupted = new ApparelPresentationRequest(Outfitter, "Fitting-2", "Pawn-1", "Sash-1", "Folded");
        var otherOwner = new ApparelPresentationRequest(Tailor, "Fitting-1", "Pawn-1", "Sash-1", "GroundDisplay");
        var active = new List<ApparelPresentationRequest> { otherOwner, ending, interrupted, alsoEnding };

        var endingRequests = ApparelPresentationQueries.SelectForActivity(active, "Example.Outfitter", "Fitting-1");

        Assert.Equal([ending, alsoEnding], endingRequests);
        Assert.Equal([otherOwner, ending, interrupted, alsoEnding], active);
        foreach (var request in endingRequests)
            Assert.True(active.Remove(request));

        var interruptedRequest = Assert.Single(
            ApparelPresentationQueries.SelectForActivity(active, Outfitter.OwnerId, "Fitting-2"));
        Assert.Same(interrupted, interruptedRequest);
        Assert.True(active.Remove(interruptedRequest));
        Assert.Same(otherOwner, Assert.Single(active));
        Assert.Empty(ApparelPresentationQueries.SelectForActivity(active, Outfitter.OwnerId, "Fitting-1"));
    }

    [Fact]
    public void SelectForActivity_PreservesConflictsInAReadOnlySnapshot()
    {
        var hidden = new ApparelPresentationRequest(Outfitter, "Fitting-1", "Pawn-1", "Sash-1", "Hide");
        var folded = new ApparelPresentationRequest(Outfitter, "Fitting-1", "Pawn-1", "Sash-1", "Folded");
        var duplicate = new ApparelPresentationRequest(Outfitter, "Fitting-1", "Pawn-1", "Sash-1", "Hide");
        var active = new List<ApparelPresentationRequest> { folded, hidden, duplicate };

        var matches = ApparelPresentationQueries.SelectForActivity(active, Outfitter.OwnerId, "Fitting-1");
        active.Clear();

        Assert.Equal([folded, hidden, duplicate], matches);
        Assert.Throws<NotSupportedException>(() => ((IList<ApparelPresentationRequest>)matches).Clear());
    }

    [Fact]
    public void SelectForActivity_HandlesEmptyCollectionsAndMatchesActivityExactly()
    {
        var request = new ApparelPresentationRequest(Outfitter, "Fitting-1", "Pawn-1", "Sash-1", "Hide");

        Assert.Empty(ApparelPresentationQueries.SelectForActivity([], Outfitter.OwnerId, "Fitting-1"));
        Assert.Empty(ApparelPresentationQueries.SelectForActivity([request], Outfitter.OwnerId, "fitting-1"));
        Assert.Empty(ApparelPresentationQueries.SelectForActivity([request], Tailor.OwnerId, "Fitting-1"));
    }

    [Fact]
    public void SelectForActivity_RejectsNullCollectionOrEntry()
    {
        Assert.Equal("requests", Assert.Throws<ArgumentNullException>(() =>
            ApparelPresentationQueries.SelectForActivity(null!, Outfitter.OwnerId, "Fitting-1")).ParamName);
        Assert.Equal("requests", Assert.Throws<ArgumentException>(() =>
            ApparelPresentationQueries.SelectForActivity([null!], Outfitter.OwnerId, "Fitting-1")).ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(" leading")]
    [InlineData("trailing ")]
    public void SelectForActivity_RejectsInvalidScope(string? invalidKey)
    {
        Assert.Equal("ownerId", Assert.ThrowsAny<ArgumentException>(() =>
            ApparelPresentationQueries.SelectForActivity([], invalidKey!, "Fitting-1")).ParamName);
        Assert.Equal("activityId", Assert.ThrowsAny<ArgumentException>(() =>
            ApparelPresentationQueries.SelectForActivity([], Outfitter.OwnerId, invalidKey!)).ParamName);
    }
}
