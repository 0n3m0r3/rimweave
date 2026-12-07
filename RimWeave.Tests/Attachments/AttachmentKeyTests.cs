using RimWeave.Attachments;
using Xunit;

namespace RimWeave.Tests.Attachments;

public sealed class AttachmentKeyTests
{
    [Fact]
    public void Keys_NormalizeNamespacesInvariantlyAndPreserveLocalCase()
    {
        var key = new AttachmentKey("FUTURE.INTEGRATION", "Seat");
        Assert.Equal("future.integration", key.NamespaceId);
        Assert.Equal("Seat", key.LocalId);
        Assert.Equal(new AttachmentKey("future.integration", "Seat"), key);
        Assert.NotEqual(new AttachmentKey("future.integration", "seat"), key);
        Assert.NotEqual(new AttachmentKey("other.integration", "Seat"), key);

        var point = new AttachmentPointKey("FUTURE.INTEGRATION", "RightGrip");
        Assert.Equal("future.integration", point.NamespaceId);
        Assert.Equal("RightGrip", point.LocalId);
        Assert.Equal(new AttachmentPointKey("future.integration", "RightGrip"), point);
        Assert.NotEqual(new AttachmentPointKey("future.integration", "rightgrip"), point);
        Assert.NotEqual(new AttachmentPointKey("other.integration", "RightGrip"), point);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(" padded ")]
    public void Keys_RejectInvalidIdentifiers(string? identifier)
    {
        var attachmentNamespace = Assert.ThrowsAny<ArgumentException>(() => new AttachmentKey(identifier!, "link"));
        var attachmentLocalId = Assert.ThrowsAny<ArgumentException>(() => new AttachmentKey("example", identifier!));
        var pointNamespace = Assert.ThrowsAny<ArgumentException>(() => new AttachmentPointKey(identifier!, "point"));
        var pointLocalId = Assert.ThrowsAny<ArgumentException>(() => new AttachmentPointKey("example", identifier!));

        Assert.Equal("namespaceId", attachmentNamespace.ParamName);
        Assert.Equal("localId", attachmentLocalId.ParamName);
        Assert.Equal("namespaceId", pointNamespace.ParamName);
        Assert.Equal("localId", pointLocalId.ParamName);
    }
}
