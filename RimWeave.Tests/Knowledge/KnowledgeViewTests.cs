using RimWeave.Contributions;
using RimWeave.Knowledge;
using Xunit;

namespace RimWeave.Tests.Knowledge;

public sealed class KnowledgeViewTests
{
    private static readonly ContributionId FactId = new("example.incidents", "incident-42");
    private const string FirstObserver = "pawn-1";
    private const string SecondObserver = "pawn-2";

    [Fact]
    public void EachObserverSeesOnlyTheFieldsExplicitlyReportedForThatFact()
    {
        var fact = new KnowledgeFact(FactId, new Dictionary<string, string>
        {
            ["kind"] = "object-moved",
            ["actor-id"] = "pawn-3",
            ["actor-role"] = "caretaker",
            ["item-id"] = "item-7"
        });
        var kind = Observe(fact.Id, FirstObserver, Fields("kind", "object-moved"));
        var item = Observe(fact.Id, SecondObserver, Fields("item-id", "item-7"));
        var otherFact = Observe(new ContributionId(FactId.OwnerId, "incident-43"),
            FirstObserver, Fields("actor-id", "pawn-4"));
        KnowledgeObservation[] reports = [kind, item, otherFact];

        var first = KnowledgeView.Read(new ContributionId("Example.Incidents", "incident-42"),
            FirstObserver, reports);
        var second = KnowledgeView.Read(fact.Id, SecondObserver, reports);

        Assert.Equal(fact.Id, first.FactId);
        Assert.Equal(FirstObserver, first.ObserverId);
        Assert.Same(kind, Assert.Single(first.Observations));
        Assert.Same(item, Assert.Single(second.Observations));
        Assert.Equal(KnowledgeFieldStatus.Known, first.ReadField("kind").Status);
        Assert.Equal("object-moved", first.ReadField("kind").Value);
        Assert.Equal("item-7", second.ReadField("item-id").Value);
        AssertUnknown(first, "item-id");
        AssertUnknown(second, "kind");
        AssertUnknown(first, "actor-id");
        AssertUnknown(first, "actor-role");
        AssertUnknown(second, "actor-id");
        AssertUnknown(second, "actor-role");
        AssertUnknown(first, "Kind");
        Assert.Equal("pawn-3", fact.Fields["actor-id"]);
        Assert.Equal("caretaker", fact.Fields["actor-role"]);
    }

    [Fact]
    public void AbsenceAndAwarenessWithoutKnownFieldsAreDistinguishable()
    {
        var awareness = Observe(FactId, FirstObserver, []);
        var absent = KnowledgeView.Read(FactId, "Pawn-1", [awareness]);
        var aware = KnowledgeView.Read(FactId, FirstObserver, [awareness]);

        Assert.Empty(absent.Observations);
        Assert.Empty(absent.MetadataErrors);
        Assert.Same(awareness, Assert.Single(aware.Observations));
        Assert.Null(awareness.Metadata.Identity);
        Assert.Null(awareness.Metadata.Origin);
        AssertUnknown(absent, "actor-id");
        AssertUnknown(aware, "actor-id");
    }

    [Fact]
    public void EqualReportsAgreeAndKeepEachSourceWithoutCountingRepeatedInstances()
    {
        var directMetadata = new ContributionMetadata();
        directMetadata.AssignIdentity(new ContributionId("example.witnesses", "report-1"));
        directMetadata.DescribeOrigin(
            new ContributionOrigin(new ContributionOriginType("example.witnesses", "saw"), "Pawn-4"));
        var relayedMetadata = new ContributionMetadata();
        relayedMetadata.AssignIdentity(new ContributionId("example.messenger", "report-2"));
        relayedMetadata.DescribeOrigin(
            new ContributionOrigin(new ContributionOriginType("example.messenger", "heard"), "Pawn-5"));
        var direct = Observe(FactId, FirstObserver, Fields("kind", "object-moved"), directMetadata);
        var repeat = Observe(FactId, FirstObserver, Fields("kind", "object-moved"), directMetadata);
        var relayed = Observe(FactId, FirstObserver, Fields("kind", "object-moved"), relayedMetadata);
        var view = KnowledgeView.Read(FactId, FirstObserver, [direct, direct, repeat, relayed]);

        Assert.Equal(new[] { direct, repeat, relayed }, view.Observations);
        Assert.Equal(new ContributionId("example.witnesses", "report-1"), view.Observations[0].Metadata.Identity);
        Assert.Same(directMetadata.Origin, view.Observations[0].Metadata.Origin);
        Assert.Equal("Pawn-4", view.Observations[0].Metadata.Origin?.SourceReference);
        Assert.Same(relayedMetadata.Origin, view.Observations[2].Metadata.Origin);
        Assert.Equal("Pawn-5", view.Observations[2].Metadata.Origin?.SourceReference);

        var reading = view.ReadField("kind");
        Assert.Equal(KnowledgeFieldStatus.Known, reading.Status);
        Assert.Equal("object-moved", reading.Value);
        Assert.Equal("object-moved", Assert.Single(reading.ReportedValues));
    }

    [Fact]
    public void ConflictsKeepAllValuesInEitherInputOrderAndDoNotAffectOtherFields()
    {
        var first = Observe(FactId, FirstObserver, Fields("actor-id", "pawn-3"));
        var second = Observe(FactId, FirstObserver, Fields("actor-id", "Pawn-3"));
        var independent = Observe(FactId, FirstObserver, Fields("kind", "object-moved"));

        KnowledgeObservation[][] orders = [[first, second, independent], [independent, second, first]];
        foreach (var reports in orders)
        {
            var view = KnowledgeView.Read(FactId, FirstObserver, reports);
            var reading = view.ReadField("actor-id");

            Assert.Equal(KnowledgeFieldStatus.Conflicting, reading.Status);
            Assert.Null(reading.Value);
            Assert.Equal(new[] { "Pawn-3", "pawn-3" }, reading.ReportedValues);
            Assert.Equal(reports, view.Observations);
            Assert.Equal("object-moved", view.ReadField("kind").Value);
        }
    }

    [Fact]
    public void UnreadableMetadataIsPreservedOnlyInScopeAndPreventsACompleteReading()
    {
        const string error = "Cannot read saved report attribution.";
        var valid = Observe(FactId, FirstObserver, Fields("kind", "object-moved"));
        var invalid = Observe(FactId, FirstObserver, Fields("kind", "different-report"),
            ContributionMetadata.Unavailable(error));
        var otherObserver = Observe(FactId, SecondObserver, [],
            ContributionMetadata.Unavailable("Other observer's report."));
        var otherFact = Observe(new ContributionId(FactId.OwnerId, "incident-43"), FirstObserver, [],
            ContributionMetadata.Unavailable("Other fact's report."));
        var view = KnowledgeView.Read(FactId, FirstObserver, [valid, invalid, invalid, otherObserver, otherFact]);

        Assert.Same(valid, Assert.Single(view.Observations));
        Assert.Equal(error, Assert.Single(view.MetadataErrors));
        var reading = view.ReadField("kind");
        Assert.Equal(KnowledgeFieldStatus.InvalidMetadata, reading.Status);
        Assert.Null(reading.Value);
        Assert.Equal("object-moved", Assert.Single(reading.ReportedValues));
        var missing = view.ReadField("actor-role");
        Assert.Equal(KnowledgeFieldStatus.InvalidMetadata, missing.Status);
        Assert.Empty(missing.ReportedValues);

        var unrelatedErrors = KnowledgeView.Read(FactId, FirstObserver, [valid, otherObserver, otherFact]);
        Assert.Empty(unrelatedErrors.MetadataErrors);
        Assert.Equal(KnowledgeFieldStatus.Known, unrelatedErrors.ReadField("kind").Status);
    }

    [Fact]
    public void FieldsAndReportsAreReadOnlySnapshotsOfCallerCollections()
    {
        var fields = new Dictionary<string, string> { ["kind"] = "object-moved" };
        var fact = new KnowledgeFact(FactId, fields);
        var observation = Observe(FactId, FirstObserver, fields);
        var reports = new List<KnowledgeObservation> { observation };
        var enumerations = 0;
        var view = KnowledgeView.Read(FactId, FirstObserver, EnumerateOnce());
        fields["kind"] = "changed";
        reports.Clear();

        Assert.Equal(1, enumerations);
        Assert.Equal("object-moved", fact.Fields["kind"]);
        Assert.Equal("object-moved", view.ReadField("kind").Value);
        Assert.Throws<NotSupportedException>(() => ((IDictionary<string, string>)fact.Fields).Clear());
        Assert.Throws<NotSupportedException>(() => ((IDictionary<string, string>)observation.Fields).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList<KnowledgeObservation>)view.Observations).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList<string>)view.ReadField("kind").ReportedValues).Clear());

        IEnumerable<KnowledgeObservation> EnumerateOnce()
        {
            enumerations++;
            foreach (var report in reports)
                yield return report;
        }
    }

    [Theory]
    [InlineData(null, "value")]
    [InlineData("", "value")]
    [InlineData(" key", "value")]
    [InlineData("key", null)]
    [InlineData("key", " ")]
    [InlineData("key", "value ")]
    public void ConstructorsRejectInvalidFields(string? key, string? value)
    {
        var fields = Fields(key!, value!);

        Assert.ThrowsAny<ArgumentException>(() => new KnowledgeFact(FactId, fields));
        Assert.ThrowsAny<ArgumentException>(() => Observe(FactId, FirstObserver, fields));
    }

    [Fact]
    public void ConstructorsRejectDuplicateFieldKeys()
    {
        KeyValuePair<string, string>[] fields = [new("kind", "same"), new("kind", "same")];

        Assert.Throws<ArgumentException>(() => new KnowledgeFact(FactId, fields));
        Assert.Throws<ArgumentException>(() => Observe(FactId, FirstObserver, fields));
    }

    [Fact]
    public void ConstructorsAndReadsRejectMalformedInputs()
    {
        Assert.Throws<ArgumentNullException>(() => new KnowledgeFact(null!, []));
        Assert.Throws<ArgumentNullException>(() => new KnowledgeFact(FactId, null!));
        Assert.Throws<ArgumentNullException>(() => Observe(null!, FirstObserver, []));
        Assert.Throws<ArgumentNullException>(() => Observe(FactId, FirstObserver, null!));
        Assert.Throws<ArgumentNullException>(() => new KnowledgeObservation(FactId, FirstObserver, null!, []));
        Assert.Throws<ArgumentException>(() => Observe(FactId, " pawn-1", []));
        Assert.Throws<ArgumentNullException>(() => KnowledgeView.Read(null!, FirstObserver, []));
        Assert.Throws<ArgumentNullException>(() => KnowledgeView.Read(FactId, FirstObserver, null!));
        Assert.Throws<ArgumentException>(() => KnowledgeView.Read(FactId, " ", []));
        Assert.Throws<ArgumentException>(() => KnowledgeView.Read(FactId, FirstObserver, [null!]));
        var view = KnowledgeView.Read(FactId, FirstObserver, []);
        Assert.Throws<ArgumentException>(() => view.ReadField(" kind"));
    }

    private static void AssertUnknown(KnowledgeView view, string field)
    {
        var reading = view.ReadField(field);
        Assert.Equal(KnowledgeFieldStatus.Unknown, reading.Status);
        Assert.Null(reading.Value);
        Assert.Empty(reading.ReportedValues);
    }

    private static KeyValuePair<string, string>[] Fields(string key, string value) => [new(key, value)];

    private static KnowledgeObservation Observe(ContributionId factId, string observerId,
        IEnumerable<KeyValuePair<string, string>> fields, ContributionMetadata? metadata = null) =>
        new(factId, observerId, metadata ?? new ContributionMetadata(), fields);
}
