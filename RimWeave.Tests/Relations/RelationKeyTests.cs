using RimWeave.Relations;
using Xunit;

namespace RimWeave.Tests.Relations;

public sealed class RelationKeyTests
{
    [Fact]
    public void Keys_NormalizeOnlyTheNamespace()
    {
        var relation = new RelationKey("EXAMPLE.LINKS", "Sponsorship");
        var role = new RelationRoleKey("EXAMPLE.ROLES", "Sponsor");

        Assert.Equal("example.links", relation.NamespaceId);
        Assert.Equal("Sponsorship", relation.LocalId);
        Assert.Equal(new RelationKey("example.links", "Sponsorship"), relation);
        Assert.NotEqual(new RelationKey("example.links", "sponsorship"), relation);
        Assert.NotEqual(new RelationKey("other.links", "Sponsorship"), relation);

        Assert.Equal("example.roles", role.NamespaceId);
        Assert.Equal("Sponsor", role.LocalId);
        Assert.Equal(new RelationRoleKey("example.roles", "Sponsor"), role);
        Assert.NotEqual(new RelationRoleKey("example.roles", "sponsor"), role);
        Assert.NotEqual(new RelationRoleKey("other.roles", "Sponsor"), role);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(" padded")]
    [InlineData("padded ")]
    public void Keys_RejectInvalidIdentifierParts(string? invalid)
    {
        Assert.Equal("namespaceId", Assert.ThrowsAny<ArgumentException>(() => new RelationKey(invalid!, "Link")).ParamName);
        Assert.Equal("namespaceId", Assert.ThrowsAny<ArgumentException>(() => new RelationRoleKey(invalid!, "Role")).ParamName);
        Assert.Equal("localId", Assert.ThrowsAny<ArgumentException>(() => new RelationKey("example.links", invalid!)).ParamName);
        Assert.Equal("localId", Assert.ThrowsAny<ArgumentException>(() => new RelationRoleKey("example.roles", invalid!)).ParamName);
    }
}
