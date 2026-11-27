using RimWeave.Locks;
using Xunit;

namespace RimWeave.Tests.Locks;

public sealed class LockReleaseMeansTests
{
    private static readonly LockReleaseMeansType BrassKey = new("example.locks", "brass-key");

    [Fact]
    public void Constructor_PreservesCustomTypeAndOpaqueReferenceVerbatim()
    {
        var means = new LockReleaseMeans(BrassKey, "example.locks:Key_42");

        Assert.Same(BrassKey, means.Type);
        Assert.Equal("example.locks:Key_42", means.Reference);
    }

    [Fact]
    public void Constructor_AllowsOmittedReferenceWithoutInventingOne()
    {
        var means = new LockReleaseMeans(BrassKey);

        Assert.Equal(BrassKey, means.Type);
        Assert.Null(means.Reference);
    }

    [Fact]
    public void Equality_UsesNormalizedTypeAndCaseSensitiveReference()
    {
        var means = new LockReleaseMeans(BrassKey, "example.locks:Key_42");

        Assert.Equal(means, new LockReleaseMeans(
            new LockReleaseMeansType("EXAMPLE.LOCKS", "brass-key"), "example.locks:Key_42"));
        Assert.NotEqual(means, new LockReleaseMeans(
            new LockReleaseMeansType("example.locks", "iron-key"), "example.locks:Key_42"));
        Assert.NotEqual(means, new LockReleaseMeans(BrassKey, "example.locks:key_42"));
        Assert.NotEqual(means, new LockReleaseMeans(BrassKey));
    }

    [Fact]
    public void Constructor_RejectsNullType()
    {
        var error = Assert.Throws<ArgumentNullException>(() => new LockReleaseMeans(null!));

        Assert.Equal("type", error.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    [InlineData(" Key_42")]
    [InlineData("Key_42 ")]
    public void Constructor_RejectsInvalidReferences(string reference)
    {
        var error = Assert.ThrowsAny<ArgumentException>(() =>
            new LockReleaseMeans(BrassKey, reference));

        Assert.Equal("reference", error.ParamName);
    }
}
