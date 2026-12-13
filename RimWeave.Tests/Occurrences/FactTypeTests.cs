using RimWeave.Occurrences;
using Xunit;

namespace RimWeave.Tests.Occurrences;

public sealed class FactTypeTests
{
    [Fact]
    public void Constructor_NormalizesOnlyTheNamespace()
    {
        var type = new FactType("EXAMPLE.PROGRESS", "StepCompleted");

        Assert.Equal("example.progress", type.NamespaceId);
        Assert.Equal("StepCompleted", type.LocalId);
        Assert.Equal(type, new FactType("example.progress", "StepCompleted"));
        Assert.NotEqual(type, new FactType("example.progress", "stepCompleted"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t")]
    [InlineData(" surrounded ")]
    public void Constructor_RejectsInvalidIdentifiers(string? value)
    {
        var invalidNamespace = Assert.ThrowsAny<ArgumentException>(() =>
            new FactType(value!, "StepCompleted"));
        var invalidLocalName = Assert.ThrowsAny<ArgumentException>(() =>
            new FactType("example.progress", value!));

        Assert.Equal("namespaceId", invalidNamespace.ParamName);
        Assert.Equal("localId", invalidLocalName.ParamName);
    }
}
