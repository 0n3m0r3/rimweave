using RimWeave.Preferences;
using Xunit;

namespace RimWeave.Tests.Preferences;

public sealed class PreferenceKeyTests
{
    [Fact]
    public void KeysNormalizeNamespaceAndPreserveLocalIdCase()
    {
        var preference = new PreferenceKey("EXAMPLE.Custom", "OutdoorActivity");
        var context = new PreferenceContextKey("EXAMPLE.Custom", "OutdoorActivity");

        Assert.Equal("example.custom", preference.NamespaceId);
        Assert.Equal("OutdoorActivity", preference.LocalId);
        Assert.Equal(new PreferenceKey("example.custom", "OutdoorActivity"), preference);
        Assert.NotEqual(new PreferenceKey("example.custom", "outdooractivity"), preference);

        Assert.Equal("example.custom", context.NamespaceId);
        Assert.Equal("OutdoorActivity", context.LocalId);
        Assert.Equal(new PreferenceContextKey("example.custom", "OutdoorActivity"), context);
        Assert.NotEqual(new PreferenceContextKey("example.custom", "outdooractivity"), context);
        Assert.False(preference.Equals((object)context));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(" padded")]
    [InlineData("padded ")]
    public void KeysRejectInvalidIdentifierParts(string? invalid)
    {
        Assert.ThrowsAny<ArgumentException>(() => new PreferenceKey(invalid!, "Activity"));
        Assert.ThrowsAny<ArgumentException>(() => new PreferenceKey("example", invalid!));
        Assert.ThrowsAny<ArgumentException>(() => new PreferenceContextKey(invalid!, "Activity"));
        Assert.ThrowsAny<ArgumentException>(() => new PreferenceContextKey("example", invalid!));
    }
}
