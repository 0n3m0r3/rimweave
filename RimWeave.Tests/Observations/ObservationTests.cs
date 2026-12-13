using RimWeave.Contributions;
using RimWeave.Observations;
using Xunit;

namespace RimWeave.Tests.Observations;

public sealed class ObservationTests
{
    [Fact]
    public void ReportKeepsObserverSubjectContextSourceAndMomentDistinct()
    {
        var metadata = new ContributionMetadata();
        var identity = new ContributionId("example.privacy", "witness-report");
        var origin = new ContributionOrigin(
            new ContributionOriginType("example.privacy", "direct-check"), "check:18");
        metadata.AssignIdentity(identity);
        metadata.DescribeOrigin(origin);

        var report = new Observation(metadata,
            observerReference: "pawn:Witness", subjectReference: "meeting:12",
            contextReference: "room:Study", tick: 4600,
            isPresent: true, hasLineOfSight: true, hasPerceived: true);

        Assert.Same(metadata, report.Metadata);
        Assert.Equal(identity, report.Metadata.Identity);
        Assert.Equal(origin.Type, report.Metadata.Origin?.Type);
        Assert.Equal("check:18", report.Metadata.Origin?.SourceReference);
        Assert.Equal("pawn:Witness", report.ObserverReference);
        Assert.Equal("meeting:12", report.SubjectReference);
        Assert.Equal("room:Study", report.ContextReference);
        Assert.Equal(4600L, report.Tick);
        Assert.True(report.IsPresent);
        Assert.True(report.HasLineOfSight);
        Assert.True(report.HasPerceived);
    }

    [Fact]
    public void SleepingWitnessCanBePresentWithClearSightAndReportedNonPerception()
    {
        var report = new Observation(new ContributionMetadata(),
            observerReference: "pawn:Sleeper", subjectReference: "meeting:12",
            contextReference: "room:Study", isPresent: true, hasLineOfSight: true, hasPerceived: false);

        Assert.True(report.IsPresent);
        Assert.True(report.HasLineOfSight);
        Assert.False(report.HasPerceived);
    }

    [Fact]
    public void ObstructedOutsideWitnessCanHaveUnknownPerception()
    {
        var report = new Observation(new ContributionMetadata(),
            observerReference: "pawn:Outside", subjectReference: "meeting:12",
            contextReference: "room:Study", isPresent: false, hasLineOfSight: false);

        Assert.False(report.IsPresent);
        Assert.False(report.HasLineOfSight);
        Assert.Null(report.HasPerceived);
    }

    [Fact]
    public void ClearSightDoesNotSupplyMissingPerception()
    {
        var report = new Observation(new ContributionMetadata(), hasLineOfSight: true);

        Assert.Null(report.IsPresent);
        Assert.True(report.HasLineOfSight);
        Assert.Null(report.HasPerceived);
    }

    [Fact]
    public void ProviderCanReportPerceptionWithoutSightOrLocalContext()
    {
        var report = new Observation(new ContributionMetadata(),
            observerReference: "pawn:Listener", subjectReference: "signal:11",
            hasLineOfSight: false, hasPerceived: true);

        Assert.Null(report.ContextReference);
        Assert.Null(report.IsPresent);
        Assert.False(report.HasLineOfSight);
        Assert.True(report.HasPerceived);
    }

    [Fact]
    public void AllObservationDetailsCanBeUnknown()
    {
        var report = new Observation(new ContributionMetadata());

        Assert.Null(report.ObserverReference);
        Assert.Null(report.SubjectReference);
        Assert.Null(report.ContextReference);
        Assert.Null(report.Metadata.Identity);
        Assert.Null(report.Metadata.Origin);
        Assert.Null(report.Tick);
        Assert.Null(report.IsPresent);
        Assert.Null(report.HasLineOfSight);
        Assert.Null(report.HasPerceived);
    }

    [Fact]
    public void ObservationRequiresMetadata()
    {
        Assert.Throws<ArgumentNullException>("metadata", () => new Observation(null!));
    }

    [Fact]
    public void SuppliedReferencesMustBeNonblankAndWithoutSurroundingWhitespace()
    {
        var metadata = new ContributionMetadata();

        Assert.Throws<ArgumentException>("observerReference", () => new Observation(metadata, observerReference: ""));
        Assert.Throws<ArgumentException>("subjectReference", () => new Observation(metadata, subjectReference: " "));
        Assert.Throws<ArgumentException>("contextReference", () => new Observation(metadata, contextReference: " room:Study"));
    }
}
