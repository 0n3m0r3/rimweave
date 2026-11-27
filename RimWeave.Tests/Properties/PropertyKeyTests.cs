using RimWeave.Properties;
using Xunit;

namespace RimWeave.Tests.Properties;

public sealed class PropertyKeyTests
{
    [Theory]
    [InlineData("example.body", "length")]
    [InlineData("example.biology", "fertility-factor")]
    [InlineData("future.mod", "unseen-capability")]
    public void Constructor_AcceptsCustomKeysWithoutRegistration(string namespaceId, string localId)
    {
        var key = new PropertyKey(namespaceId, localId);

        Assert.Equal(namespaceId, key.NamespaceId);
        Assert.Equal(localId, key.LocalId);
    }

    [Fact]
    public void Equality_NormalizesOnlyTheNamespace()
    {
        var key = new PropertyKey("EXAMPLE.BODY", "length");
        var same = new PropertyKey("example.body", "length");
        var otherLocal = new PropertyKey("example.body", "Length");

        Assert.Equal("example.body", key.NamespaceId);
        Assert.Equal(key, same);
        Assert.NotEqual(key, otherLocal);
        Assert.Equal(2, new HashSet<PropertyKey> { key, same, otherLocal }.Count);
    }

    [Fact]
    public void Equality_DistinguishesNamespacesWithTheSameLocalName()
    {
        Assert.NotEqual(
            new PropertyKey("example.first", "size"),
            new PropertyKey("example.second", "size"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(" example.body ")]
    public void Constructor_RejectsInvalidNamespaces(string? namespaceId)
    {
        var error = Assert.ThrowsAny<ArgumentException>(() =>
            new PropertyKey(namespaceId!, "length"));

        Assert.Equal("namespaceId", error.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(" length ")]
    public void Constructor_RejectsInvalidLocalNames(string? localId)
    {
        var error = Assert.ThrowsAny<ArgumentException>(() =>
            new PropertyKey("example.body", localId!));

        Assert.Equal("localId", error.ParamName);
    }
}
