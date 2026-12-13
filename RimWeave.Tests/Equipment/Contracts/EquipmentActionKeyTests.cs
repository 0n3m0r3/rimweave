using RimWeave.Equipment;
using Xunit;

namespace RimWeave.Tests.Equipment.Contracts;

public sealed class EquipmentActionKeyTests
{
    [Fact]
    public void Equality_NormalizesNamespaceAndKeepsLocalCase()
    {
        var key = new EquipmentActionKey("INVENTED.VOCABULARY", "RemoveEquipment");

        Assert.Equal("invented.vocabulary", key.NamespaceId);
        Assert.Equal("RemoveEquipment", key.LocalId);
        Assert.Equal(new EquipmentActionKey("invented.vocabulary", "RemoveEquipment"), key);
        Assert.NotEqual(new EquipmentActionKey("invented.vocabulary", "removeEquipment"), key);
        Assert.NotEqual(new EquipmentActionKey("other.vocabulary", "RemoveEquipment"), key);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(" whitespace ")]
    public void Constructor_RejectsInvalidParts(string? value)
    {
        Assert.Equal("namespaceId", Assert.ThrowsAny<ArgumentException>(
            () => new EquipmentActionKey(value!, "RemoveEquipment")).ParamName);
        Assert.Equal("localId", Assert.ThrowsAny<ArgumentException>(
            () => new EquipmentActionKey("invented.vocabulary", value!)).ParamName);
    }
}
