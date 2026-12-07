using RimWeave.Attachments;
using RimWeave.Contributions;
using Xunit;

namespace RimWeave.Tests.Attachments;

public sealed class AttachmentOperationsTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void Read_DescribesAPassiveLinkToAnotherSubjectWithOptionalPoints(bool hasSubjectPoint, bool hasSupportPoint)
    {
        var subject = new Endpoint("subject");
        var support = new Endpoint("other subject");
        var attachment = new TestAttachment<Endpoint>(subject, support, "link")
        {
            SubjectPoint = hasSubjectPoint ? new AttachmentPointKey("example", "Grip") : null,
            SupportPoint = hasSupportPoint ? new AttachmentPointKey("example", "Handle") : null
        };

        var result = AttachmentOperations.Read(attachment);

        Assert.Equal(AttachmentReadStatus.Observed, result.Status);
        Assert.Equal(AttachmentState.Active, result.State);
        Assert.Same(attachment, result.Source);
        Assert.Equal(attachment.Metadata.Identity, result.Identity);
        Assert.Equal(attachment.Key, result.Key);
        Assert.Same(subject, result.Subject);
        Assert.Same(support, result.Support);
        Assert.Equal(attachment.SubjectPoint, result.SubjectPoint);
        Assert.Equal(attachment.SupportPoint, result.SupportPoint);
    }

    [Fact]
    public void Read_DescribesALinkToADifferentSupportType()
    {
        var attachment = new TestAttachment<Device>(new Endpoint("subject"), new Device(), "device");

        var result = AttachmentOperations.Read(attachment);

        Assert.Equal(AttachmentState.Active, result.State);
        Assert.Same(attachment.Subject, result.Subject);
        Assert.Same(attachment.Support, result.Support);
    }

    [Theory]
    [InlineData(AttachmentState.Detached)]
    [InlineData(AttachmentState.SubjectUnavailable)]
    [InlineData(AttachmentState.SupportUnavailable)]
    [InlineData(AttachmentState.Invalid)]
    public void ReadAndReadScope_ExposeLifecycleChangesEvenWhenReferencesAreRetained(AttachmentState state)
    {
        var attachment = new TestAttachment<Endpoint>(new Endpoint("subject"), new Endpoint("support"), "link");
        var previous = AttachmentOperations.Read(attachment);

        attachment.State = state;
        var current = AttachmentOperations.Read(attachment);
        var scoped = Assert.Single(AttachmentOperations.ReadScope(new[] { attachment }, attachment.Subject, attachment.Support));

        Assert.Equal(AttachmentState.Active, previous.State);
        Assert.Equal(AttachmentReadStatus.Observed, current.Status);
        Assert.Equal(state, current.State);
        Assert.Equal(state, scoped.State);
    }

    [Theory]
    [InlineData(false, true, AttachmentState.SubjectUnavailable)]
    [InlineData(true, false, AttachmentState.SupportUnavailable)]
    [InlineData(false, false, AttachmentState.SubjectUnavailable)]
    public void ReadAndReadScope_ReportMissingEndpointWhenProviderStillReportsActive(
        bool hasSubject, bool hasSupport, AttachmentState expected)
    {
        var attachment = new TestAttachment<Endpoint>(
            hasSubject ? new Endpoint("subject") : null, hasSupport ? new Endpoint("support") : null, "link");

        Assert.Equal(expected, AttachmentOperations.Read(attachment).State);
        Assert.Equal(expected, Assert.Single(AttachmentOperations.ReadScope(new[] { attachment })).State);
        Assert.Equal(AttachmentState.Active, attachment.State);
    }

    [Fact]
    public void ReadScope_FiltersBothEndpointsByReferenceAndDeduplicatesOnlyRepeatedProviders()
    {
        var subject = new Endpoint("same subject value");
        var support = new Endpoint("same support value");
        var first = new TestAttachment<Endpoint>(subject, support, "first");
        var second = new TestAttachment<Endpoint>(subject, support, "second");
        var sharedIdentity = new TestAttachment<Endpoint>(subject, support, "first");
        var otherSubject = new TestAttachment<Endpoint>(new Endpoint(subject.Name), support, "otherSubject");
        var otherSupport = new TestAttachment<Endpoint>(subject, new Endpoint(support.Name), "otherSupport");
        int enumerations = 0;
        IEnumerable<TestAttachment<Endpoint>> Candidates()
        {
            enumerations++;
            yield return first;
            yield return second;
            yield return first;
            yield return sharedIdentity;
            yield return otherSubject;
            yield return otherSupport;
        }

        var results = AttachmentOperations.ReadScope(Candidates(), subject, support);

        Assert.Equal(1, enumerations);
        Assert.Collection(results,
            result => Assert.Same(first, result.Source),
            result => Assert.Same(second, result.Source),
            result => Assert.Same(sharedIdentity, result.Source));
        Assert.NotEqual(results[0].Identity, results[1].Identity);
        Assert.Equal(results[0].Identity, results[2].Identity);
        Assert.Equal(1, first.MetadataReads);
        Assert.Equal(1, first.StateReads);
        Assert.Equal(0, otherSubject.StateReads);
        Assert.Equal(0, otherSupport.StateReads);

        Assert.Equal(4, AttachmentOperations.ReadScope(Candidates(), subject: subject).Count);
        Assert.Equal(4, AttachmentOperations.ReadScope(Candidates(), support: support).Count);
    }

    [Fact]
    public void ReadScope_ReportsLostSupportFromSubjectWithoutMatchingAnUnreferencedSupport()
    {
        var subject = new Endpoint("subject");
        var originalSupport = new Endpoint("support");
        var attachment = new TestAttachment<Endpoint>(subject, originalSupport, "link");
        attachment.Support = null;

        var results = AttachmentOperations.ReadScope(new[] { attachment }, subject: subject);

        Assert.Equal(AttachmentState.SupportUnavailable, Assert.Single(results).State);
        Assert.Empty(AttachmentOperations.ReadScope(new[] { attachment }, support: originalSupport));
    }

    [Fact]
    public void ReadScope_PropagatesAttributionErrorsAlongsideOtherContributions()
    {
        var subject = new Endpoint("subject");
        var support = new Endpoint("support");
        var attributed = new TestAttachment<Endpoint>(subject, support, "attributed");
        var missing = new TestAttachment<Endpoint>(subject, support, null);
        var invalid = new TestAttachment<Endpoint>(null, null, null, ContributionMetadata.Unavailable("Unreadable save data"));

        var results = AttachmentOperations.ReadScope(new[] { attributed, missing, invalid, invalid }, subject, support);

        Assert.Equal(3, results.Count);
        Assert.Equal(AttachmentState.Active, Assert.Single(results, read => read.Status == AttachmentReadStatus.Observed).State);
        Assert.Same(missing, Assert.Single(results, read => read.Status == AttachmentReadStatus.MissingIdentity).Source);
        Assert.Same(invalid, Assert.Single(results, read => read.Status == AttachmentReadStatus.InvalidMetadata).Source);
        AssertUnread(missing, AttachmentReadStatus.MissingIdentity);
        AssertUnread(invalid, AttachmentReadStatus.InvalidMetadata);
    }

    [Fact]
    public void ReadScope_WithoutProvidersReturnsNoAttachments()
    {
        Assert.Empty(AttachmentOperations.ReadScope(Array.Empty<IAttachment<Endpoint, Endpoint>>()));
    }

    [Fact]
    public void Read_RejectsAnUndefinedLifecycleState()
    {
        var attachment = new TestAttachment<Endpoint>(new Endpoint("subject"), new Endpoint("support"), "link")
        {
            State = (AttachmentState)int.MaxValue
        };

        Assert.Throws<InvalidOperationException>(() => AttachmentOperations.Read(attachment));
    }

    private static void AssertUnread(TestAttachment<Endpoint> attachment, AttachmentReadStatus status)
    {
        var result = AttachmentOperations.Read(attachment);

        Assert.Equal(status, result.Status);
        Assert.Null(result.Identity);
        Assert.Null(result.State);
        Assert.Equal(0, attachment.StateReads);
    }

    private sealed record Endpoint(string Name);

    private sealed class Device;

    private sealed class TestAttachment<TSupport>(
        Endpoint? subject, TSupport? support, string? localId, ContributionMetadata? metadata = null)
        : IAttachment<Endpoint, TSupport>
        where TSupport : class
    {
        private readonly ContributionMetadata _metadata = metadata ?? CreateMetadata(localId);
        private AttachmentState _state = AttachmentState.Active;

        public int MetadataReads { get; private set; }
        public int StateReads { get; private set; }

        public ContributionMetadata Metadata
        {
            get
            {
                MetadataReads++;
                return _metadata;
            }
        }

        public AttachmentKey Key { get; } = new("example", "Grip");
        public Endpoint? Subject { get; } = subject;
        public TSupport? Support { get; set; } = support;
        public AttachmentPointKey? SubjectPoint { get; init; }
        public AttachmentPointKey? SupportPoint { get; init; }

        public AttachmentState State
        {
            get
            {
                StateReads++;
                return _state;
            }
            set => _state = value;
        }

        public override bool Equals(object? obj) => obj is TestAttachment<TSupport>;
        public override int GetHashCode() => 0;
    }

    private static ContributionMetadata CreateMetadata(string? localId)
    {
        var metadata = new ContributionMetadata();
        if (localId is not null)
            metadata.AssignIdentity(new ContributionId("example", localId));

        return metadata;
    }
}
