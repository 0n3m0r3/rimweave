using RimWeave.Contributions;
using RimWeave.Observations;
using Xunit;

namespace RimWeave.Tests.Observations;

public sealed class ObservationOperationsTests
{
    [Fact]
    public void EmptyScopeContainsNoReport()
    {
        var result = ObservationOperations.Collect([]);

        Assert.Equal(ContributionLookupStatus.NotPresent, result.Status);
        Assert.Empty(result.Matches);
        Assert.Empty(result.InvalidCandidates);
    }

    [Fact]
    public void MissingAttributionDoesNotMakeAReportInvalid()
    {
        var report = new Observation(new ContributionMetadata());

        var result = ObservationOperations.Collect([report]);

        Assert.Equal(ContributionLookupStatus.Found, result.Status);
        Assert.Same(report, Assert.Single(result.Matches));
        Assert.Empty(result.InvalidCandidates);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void ConflictingReportsRemainIndependent(bool sameIdentity, bool reversed)
    {
        var firstMetadata = new ContributionMetadata();
        var secondMetadata = new ContributionMetadata();
        firstMetadata.AssignIdentity(new ContributionId("example.first", "witness-report"));
        secondMetadata.AssignIdentity(new ContributionId(
            sameIdentity ? "example.first" : "example.second", "witness-report"));
        var first = new Observation(firstMetadata, "pawn:Witness", "meeting:12", "room:Study",
            tick: 4600, hasPerceived: true);
        var second = new Observation(secondMetadata, "pawn:Witness", "meeting:12", "room:Study",
            tick: 4600, hasPerceived: false);
        Observation[] scope = reversed ? [second, first, second] : [first, second, first];

        var result = ObservationOperations.Collect(scope);

        Assert.Equal(ContributionLookupStatus.Ambiguous, result.Status);
        Assert.Equal(2, result.Matches.Count);
        Assert.Contains(first, result.Matches);
        Assert.Contains(second, result.Matches);
        Assert.True(first.HasPerceived);
        Assert.False(second.HasPerceived);
        Assert.Empty(result.InvalidCandidates);
    }

    [Fact]
    public void UnreadableMetadataIsReportedAlongsideValidReports()
    {
        var unreadable = new Observation(ContributionMetadata.Unavailable("Invalid saved provenance."),
            hasPerceived: true);
        var valid = new Observation(new ContributionMetadata(), hasLineOfSight: true);

        var result = ObservationOperations.Collect([unreadable, valid, unreadable]);

        Assert.Equal(ContributionLookupStatus.InvalidMetadata, result.Status);
        Assert.Same(valid, Assert.Single(result.Matches));
        Assert.Null(valid.HasPerceived);
        Assert.Same(unreadable, Assert.Single(result.InvalidCandidates));
        Assert.Equal("Invalid saved provenance.", unreadable.Metadata.LoadError);
    }

    [Fact]
    public void UnreadableReportAloneDoesNotCountAsAbsence()
    {
        var report = new Observation(ContributionMetadata.Unavailable("Invalid saved provenance."));

        var result = ObservationOperations.Collect([report]);

        Assert.Equal(ContributionLookupStatus.InvalidMetadata, result.Status);
        Assert.Empty(result.Matches);
        Assert.Same(report, Assert.Single(result.InvalidCandidates));
    }

    [Fact]
    public void NullScopeAndNullCandidatesAreRejected()
    {
        Assert.Throws<ArgumentNullException>("candidates", () => ObservationOperations.Collect(null!));
        Assert.Throws<ArgumentException>(() => ObservationOperations.Collect([null!]));
    }
}
