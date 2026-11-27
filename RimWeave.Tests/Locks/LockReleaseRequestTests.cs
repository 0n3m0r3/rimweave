using RimWeave.Contributions;
using RimWeave.Locks;
using Xunit;

namespace RimWeave.Tests.Locks;

public sealed class LockReleaseRequestTests
{
    private static readonly ContributionId LockId = new("example.locks", "padlock");
    private static readonly LockReleaseMeans KeyMeans =
        new(new LockReleaseMeansType("example.locks", "brass-key"), "key-1");

    [Fact]
    public void Constructor_RetainsExactReferences()
    {
        var target = new object();
        var actor = new object();

        var request = new LockReleaseRequest<object, object>(target, LockId, actor, KeyMeans);

        Assert.Same(target, request.Target);
        Assert.Same(LockId, request.LockId);
        Assert.Same(actor, request.Actor);
        Assert.Same(KeyMeans, request.Means);
    }

    [Fact]
    public void Constructor_RejectsNullArguments()
    {
        var target = new object();
        var actor = new object();

        Assert.Equal("target", Assert.Throws<ArgumentNullException>(() =>
            new LockReleaseRequest<object, object>(null!, LockId, actor, KeyMeans)).ParamName);
        Assert.Equal("lockId", Assert.Throws<ArgumentNullException>(() =>
            new LockReleaseRequest<object, object>(target, null!, actor, KeyMeans)).ParamName);
        Assert.Equal("actor", Assert.Throws<ArgumentNullException>(() =>
            new LockReleaseRequest<object, object>(target, LockId, null!, KeyMeans)).ParamName);
        Assert.Equal("means", Assert.Throws<ArgumentNullException>(() =>
            new LockReleaseRequest<object, object>(target, LockId, actor, null!)).ParamName);
    }
}
