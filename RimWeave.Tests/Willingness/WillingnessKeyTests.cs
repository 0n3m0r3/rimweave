using RimWeave.Willingness;
using Xunit;

namespace RimWeave.Tests.Willingness;

public sealed class WillingnessKeyTests
{
    [Fact]
    public void Keys_UseOpenNamespacesAndCaseSensitiveLocalNames()
    {
        var activity = new WillingnessActivityKey("OTHER.MOD", "NewActivity");
        var role = new WillingnessRoleKey("OTHER.MOD", "NewRole");
        var boundary = new WillingnessBoundaryKey("OTHER.MOD", "NewLimit");

        Assert.Equal("other.mod", activity.NamespaceId);
        Assert.Equal("other.mod", role.NamespaceId);
        Assert.Equal("other.mod", boundary.NamespaceId);
        Assert.Equal(new WillingnessActivityKey("other.mod", "NewActivity"), activity);
        Assert.Equal(new WillingnessRoleKey("other.mod", "NewRole"), role);
        Assert.Equal(new WillingnessBoundaryKey("other.mod", "NewLimit"), boundary);
        Assert.NotEqual(new WillingnessActivityKey("other.mod", "newActivity"), activity);
        Assert.NotEqual(new WillingnessRoleKey("other.mod", "newRole"), role);
        Assert.NotEqual(new WillingnessBoundaryKey("other.mod", "newLimit"), boundary);
        Assert.NotEqual(new WillingnessBoundaryKey("another.mod", "NewLimit"), boundary);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(" spaced ")]
    public void Keys_RejectInvalidIdentifierParts(string? invalid)
    {
        AssertInvalidPart("namespaceId", () => new WillingnessActivityKey(invalid!, "custom"));
        AssertInvalidPart("namespaceId", () => new WillingnessRoleKey(invalid!, "custom"));
        AssertInvalidPart("namespaceId", () => new WillingnessBoundaryKey(invalid!, "custom"));
        AssertInvalidPart("localId", () => new WillingnessActivityKey("test.mod", invalid!));
        AssertInvalidPart("localId", () => new WillingnessRoleKey("test.mod", invalid!));
        AssertInvalidPart("localId", () => new WillingnessBoundaryKey("test.mod", invalid!));
    }

    private static void AssertInvalidPart(string parameter, Action construct)
    {
        var error = Assert.ThrowsAny<ArgumentException>(construct);
        Assert.Equal(parameter, error.ParamName);
    }
}
