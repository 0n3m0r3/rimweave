using RimWeave.Evaluation;
using Xunit;

namespace RimWeave.Tests.Evaluation;

public class EvaluationKeyTests
{
    [Fact]
    public void KeysNormalizeNamespaceInvariantlyAndPreserveLocalCase()
    {
        var role = new EvaluationRoleKey("EXAMPLE.INVITE", "Guest");
        var context = new EvaluationContextKey("EXAMPLE.INVITE", "Ceremony");

        Assert.Equal("example.invite", role.NamespaceId);
        Assert.Equal("Guest", role.LocalId);
        Assert.Equal(new EvaluationRoleKey("example.invite", "Guest"), role);
        Assert.NotEqual(new EvaluationRoleKey("example.invite", "guest"), role);
        Assert.NotEqual(new EvaluationRoleKey("example.other", "Guest"), role);
        Assert.Equal("example.invite", context.NamespaceId);
        Assert.Equal("Ceremony", context.LocalId);
        Assert.Equal(new EvaluationContextKey("example.invite", "Ceremony"), context);
        Assert.NotEqual(new EvaluationContextKey("example.invite", "ceremony"), context);
        Assert.NotEqual(new EvaluationContextKey("example.other", "Ceremony"), context);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(" leading")]
    [InlineData("trailing ")]
    public void KeysRejectInvalidParts(string? invalid)
    {
        Assert.ThrowsAny<ArgumentException>(() => new EvaluationRoleKey(invalid!, "Guest"));
        Assert.ThrowsAny<ArgumentException>(() => new EvaluationRoleKey("example.invite", invalid!));
        Assert.ThrowsAny<ArgumentException>(() => new EvaluationContextKey(invalid!, "Ceremony"));
        Assert.ThrowsAny<ArgumentException>(() => new EvaluationContextKey("example.invite", invalid!));
    }
}
