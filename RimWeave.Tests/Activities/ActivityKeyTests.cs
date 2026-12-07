using RimWeave.Activities;
using Xunit;

namespace RimWeave.Tests.Activities;

public sealed class ActivityKeyTests
{
    [Fact]
    public void Keys_NormalizeNamespacesAndPreserveLocalCase()
    {
        var activity = new ActivityKey("EXAMPLE.INDUSTRY", "Inspect");
        var role = new ActivityRoleKey("EXAMPLE.INDUSTRY", "Inspector");

        Assert.Equal("example.industry", activity.NamespaceId);
        Assert.Equal("example.industry", role.NamespaceId);
        Assert.Equal(new ActivityKey("example.industry", "Inspect"), activity);
        Assert.Equal(new ActivityRoleKey("example.industry", "Inspector"), role);
        Assert.NotEqual(new ActivityKey("example.industry", "inspect"), activity);
        Assert.NotEqual(new ActivityRoleKey("example.industry", "inspector"), role);
        Assert.NotEqual(new ActivityKey("another.mod", "Inspect"), activity);
        Assert.NotEqual(new ActivityRoleKey("another.mod", "Inspector"), role);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(" example ")]
    public void Keys_RejectInvalidIdentifiers(string? value)
    {
        Assert.Equal("namespaceId", Assert.ThrowsAny<ArgumentException>(() => new ActivityKey(value!, "Repair")).ParamName);
        Assert.Equal("namespaceId", Assert.ThrowsAny<ArgumentException>(() => new ActivityRoleKey(value!, "Worker")).ParamName);
        Assert.Equal("localId", Assert.ThrowsAny<ArgumentException>(() => new ActivityKey("example", value!)).ParamName);
        Assert.Equal("localId", Assert.ThrowsAny<ArgumentException>(() => new ActivityRoleKey("example", value!)).ParamName);
    }
}
