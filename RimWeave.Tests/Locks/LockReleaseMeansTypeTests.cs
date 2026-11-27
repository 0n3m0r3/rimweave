using RimWeave.Locks;
using Xunit;

namespace RimWeave.Tests.Locks;

public sealed class LockReleaseMeansTypeTests
{
    [Theory]
    [InlineData("example.locks", "brass-key")]
    [InlineData("example.tools", "bolt-cutter")]
    [InlineData("future.mod", "unseen-release-means")]
    public void Constructor_AcceptsCustomTypesWithoutRegistration(string namespaceId, string localId)
    {
        var type = new LockReleaseMeansType(namespaceId, localId);

        Assert.Equal(namespaceId, type.NamespaceId);
        Assert.Equal(localId, type.LocalId);
    }

    [Fact]
    public void Equality_NormalizesOnlyTheNamespace()
    {
        var type = new LockReleaseMeansType("EXAMPLE.LOCKS", "brass-key");
        var same = new LockReleaseMeansType("example.locks", "brass-key");
        var otherKey = new LockReleaseMeansType("example.locks", "Brass-Key");

        Assert.Equal("example.locks", type.NamespaceId);
        Assert.Equal(type, same);
        Assert.NotEqual(type, otherKey);
        Assert.Equal(2, new HashSet<LockReleaseMeansType> { type, same, otherKey }.Count);
    }

    [Fact]
    public void Equality_DistinguishesNamespacesWithTheSameLocalName()
    {
        Assert.NotEqual(
            new LockReleaseMeansType("example.first", "key"),
            new LockReleaseMeansType("example.second", "key"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(" example.locks ")]
    public void Constructor_RejectsInvalidNamespaces(string? namespaceId)
    {
        var error = Assert.ThrowsAny<ArgumentException>(() =>
            new LockReleaseMeansType(namespaceId!, "key"));

        Assert.Equal("namespaceId", error.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(" key ")]
    public void Constructor_RejectsInvalidLocalNames(string? localId)
    {
        var error = Assert.ThrowsAny<ArgumentException>(() =>
            new LockReleaseMeansType("example.locks", localId!));

        Assert.Equal("localId", error.ParamName);
    }
}
