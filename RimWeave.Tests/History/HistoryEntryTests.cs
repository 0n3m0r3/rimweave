using System.Globalization;
using RimWeave.Contributions;
using RimWeave.History;
using Xunit;

namespace RimWeave.Tests.History;

public sealed class HistoryEntryTests
{
    private static readonly ContributionId Fact = new("example.history", "Repair");
    private static readonly ContributionOrigin Origin = new(new("example.activity", "Work"), "Work:018");

    [Fact]
    public void PreservesSuppliedContextRolesAndOutcomes()
    {
        var context = new HistoryContext(0, "Map:7");
        var participants = new[]
        {
            new HistoryParticipant("Worker", "Pawn:12"),
            new HistoryParticipant("ToolOwner", "Pawn:12")
        };
        var outcomes = new[]
        {
            new HistoryOutcome("Completed", "Item:15"),
            new HistoryOutcome("Completed", "Item:16"),
            new HistoryOutcome("Interrupted")
        };

        var entry = new HistoryEntry(Fact, Origin, context, "Pawn:99", participants, outcomes);

        Assert.Equal(Fact, entry.Fact);
        Assert.Equal(Origin, entry.Origin);
        Assert.Equal(0L, entry.Context!.Tick);
        Assert.Equal("Map:7", entry.Context.Reference);
        Assert.Equal("Pawn:99", entry.ObserverReference);
        Assert.Equal(participants, entry.Participants);
        Assert.Equal(outcomes, entry.Outcomes);
        Assert.DoesNotContain(entry.Participants, participant => participant.Reference == entry.ObserverReference);
    }

    [Fact]
    public void CopiesInputCollectionsAndExposesReadOnlySnapshots()
    {
        var worker = new HistoryParticipant("Worker", "Pawn:12");
        var participants = new List<HistoryParticipant> { worker };
        var completed = new HistoryOutcome("Completed");
        var outcomes = new[] { completed };
        var entry = new HistoryEntry(Fact, participants: participants, outcomes: outcomes);

        participants.Clear();
        outcomes[0] = new HistoryOutcome("Interrupted");

        Assert.Equal(worker, Assert.Single(entry.Participants));
        Assert.Equal(completed, Assert.Single(entry.Outcomes));
        Assert.Throws<NotSupportedException>(() => ((IList<HistoryParticipant>)entry.Participants).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList<HistoryOutcome>)entry.Outcomes)[0] = outcomes[0]);
    }

    [Fact]
    public void PreservesOmissionAndExplicitUnknownOrigin()
    {
        var bareEntry = new HistoryEntry(Fact);
        var unknownOrigin = new HistoryEntry(Fact, new ContributionOrigin(ContributionOriginType.Unknown));
        var partialContext = new HistoryEntry(Fact, context: new HistoryContext(null, "Map:7"));

        Assert.Null(bareEntry.Origin);
        Assert.Null(bareEntry.Context);
        Assert.Null(bareEntry.ObserverReference);
        Assert.Empty(bareEntry.Participants);
        Assert.Empty(bareEntry.Outcomes);
        Assert.Null(bareEntry.SourceKey);
        Assert.Equal(ContributionOriginType.Unknown, unknownOrigin.Origin!.Type);
        Assert.Null(unknownOrigin.SourceKey);
        Assert.Null(partialContext.Context!.Tick);
        Assert.Equal("Map:7", partialContext.Context.Reference);
    }

    [Fact]
    public void SourceKeyDistinguishesProviderFactSourceAndPerspective()
    {
        var observed = new HistoryEntry(Fact, Origin, observerReference: "Pawn:12");
        var repeated = new HistoryEntry(
            new ContributionId("EXAMPLE.HISTORY", "Repair"),
            new ContributionOrigin(new ContributionOriginType("example.activity", "Work"), "Work:018"),
            observerReference: "Pawn:12",
            outcomes: [new HistoryOutcome("Completed")]);

        var key = Assert.IsType<HistorySourceKey>(observed.SourceKey);
        Assert.Equal(Fact, key.Fact);
        Assert.Equal("Work:018", key.SourceReference);
        Assert.Equal("Pawn:12", key.ObserverReference);
        Assert.Contains(repeated.SourceKey!, new HashSet<HistorySourceKey> { key });
        Assert.NotEqual(key, new HistoryEntry(Fact, Origin).SourceKey);
        Assert.NotEqual(key, new HistoryEntry(Fact, Origin, observerReference: "Pawn:13").SourceKey);
        Assert.NotEqual(key, new HistoryEntry(Fact, Origin, observerReference: "pawn:12").SourceKey);
        Assert.NotEqual(key, new HistoryEntry(Fact, new ContributionOrigin(Origin.Type, "work:018"),
            observerReference: "Pawn:12").SourceKey);
        Assert.NotEqual(key, new HistoryEntry(Fact, new ContributionOrigin(Origin.Type, "Work:019"),
            observerReference: "Pawn:12").SourceKey);
        Assert.NotEqual(key, new HistoryEntry(new ContributionId("example.history", "Inspect"), Origin,
            observerReference: "Pawn:12").SourceKey);
        Assert.NotEqual(key, new HistoryEntry(new ContributionId("other.history", "Repair"), Origin,
            observerReference: "Pawn:12").SourceKey);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(" leading")]
    [InlineData("trailing ")]
    public void RejectsMalformedIdentifiersAndReferences(string invalid)
    {
        Assert.Throws<ArgumentException>("observerReference", () => new HistoryEntry(Fact, observerReference: invalid));
        Assert.Throws<ArgumentException>("reference", () => new HistoryContext(1, invalid));
        Assert.Throws<ArgumentException>("role", () => new HistoryParticipant(invalid, "Pawn:12"));
        Assert.Throws<ArgumentException>("reference", () => new HistoryParticipant("Worker", invalid));
        Assert.Throws<ArgumentException>("kind", () => new HistoryOutcome(invalid));
        Assert.Throws<ArgumentException>("reference", () => new HistoryOutcome("Completed", invalid));
    }

    [Fact]
    public void RejectsMissingRequiredFieldsAndNullElements()
    {
        Assert.Throws<ArgumentNullException>("fact", () => new HistoryEntry(null!));
        Assert.Throws<ArgumentNullException>("role", () => new HistoryParticipant(null!, "Pawn:12"));
        Assert.Throws<ArgumentNullException>("reference", () => new HistoryParticipant("Worker", null!));
        Assert.Throws<ArgumentNullException>("kind", () => new HistoryOutcome(null!));
        Assert.Throws<ArgumentOutOfRangeException>("tick", () => new HistoryContext(-1));
        Assert.Throws<ArgumentException>("participants", () => new HistoryEntry(Fact, participants: [null!]));
        Assert.Throws<ArgumentException>("outcomes", () => new HistoryEntry(Fact, outcomes: [null!]));
    }

    [Fact]
    public async Task ReadsTheSameSnapshotConcurrentlyAcrossCultures()
    {
        var entry = new HistoryEntry(
            Fact, Origin, new HistoryContext(42, "Carte:Île"), "Pawn:İ",
            [new HistoryParticipant("Operator", "Pawn:I")],
            [new HistoryOutcome("Interrupted")]);

        // Keep concurrent reads covered on runtimes that only support invariant globalization.
        var cultures = CultureInfo.GetCultures(CultureTypes.SpecificCultures)
            .Where(culture => culture.Name is "tr-TR" or "fr-FR" or "en-US")
            .Append(CultureInfo.InvariantCulture)
            .Append(CultureInfo.CurrentCulture);

        await Task.WhenAll(cultures.Select(culture => Task.Run(() =>
        {
            var oldCulture = CultureInfo.CurrentCulture;
            var oldUiCulture = CultureInfo.CurrentUICulture;
            try
            {
                CultureInfo.CurrentCulture = culture;
                CultureInfo.CurrentUICulture = culture;
                var matchingEntry = new HistoryEntry(new ContributionId("EXAMPLE.HISTORY", "Repair"), Origin,
                    observerReference: "Pawn:İ");
                Assert.Equal(entry.SourceKey, matchingEntry.SourceKey);
                Assert.Equal("Pawn:İ", entry.ObserverReference);
                Assert.Equal(new HistoryContext(42, "Carte:Île"), entry.Context);
                Assert.Equal(new HistoryParticipant("Operator", "Pawn:I"), Assert.Single(entry.Participants));
                Assert.Equal(new HistoryOutcome("Interrupted"), Assert.Single(entry.Outcomes));
            }
            finally
            {
                CultureInfo.CurrentCulture = oldCulture;
                CultureInfo.CurrentUICulture = oldUiCulture;
            }
        })));
    }
}
