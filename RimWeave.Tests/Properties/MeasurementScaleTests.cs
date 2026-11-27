using RimWeave.Properties;
using Xunit;

namespace RimWeave.Tests.Properties;

public sealed class MeasurementScaleTests
{
    [Theory]
    [InlineData("example.metric", "centimeter")]
    [InlineData("example.body", "relative-tier")]
    [InlineData("future.mod", "custom-index")]
    public void Constructor_AcceptsCustomScalesWithoutRegistration(string namespaceId, string localId)
    {
        var scale = new MeasurementScale(namespaceId, localId);

        Assert.Equal(namespaceId, scale.NamespaceId);
        Assert.Equal(localId, scale.LocalId);
    }

    [Fact]
    public void Equality_NormalizesOnlyTheNamespace()
    {
        var scale = new MeasurementScale("EXAMPLE.METRIC", "centimeter");
        var same = new MeasurementScale("example.metric", "centimeter");
        var otherLocal = new MeasurementScale("example.metric", "Centimeter");

        Assert.Equal("example.metric", scale.NamespaceId);
        Assert.Equal(scale, same);
        Assert.NotEqual(scale, otherLocal);
        Assert.Equal(2, new HashSet<MeasurementScale> { scale, same, otherLocal }.Count);
    }

    [Fact]
    public void Equality_DistinguishesNamespacesWithTheSameLocalName()
    {
        Assert.NotEqual(
            new MeasurementScale("example.first", "ratio"),
            new MeasurementScale("example.second", "ratio"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(" example.metric ")]
    public void Constructor_RejectsInvalidNamespaces(string? namespaceId)
    {
        var error = Assert.ThrowsAny<ArgumentException>(() =>
            new MeasurementScale(namespaceId!, "centimeter"));

        Assert.Equal("namespaceId", error.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(" centimeter ")]
    public void Constructor_RejectsInvalidLocalNames(string? localId)
    {
        var error = Assert.ThrowsAny<ArgumentException>(() =>
            new MeasurementScale("example.metric", localId!));

        Assert.Equal("localId", error.ParamName);
    }
}
