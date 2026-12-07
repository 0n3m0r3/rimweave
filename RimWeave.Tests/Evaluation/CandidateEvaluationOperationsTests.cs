using RimWeave.Contributions;
using RimWeave.Evaluation;
using Xunit;

namespace RimWeave.Tests.Evaluation;

public class CandidateEvaluationOperationsTests
{
    private static readonly EvaluationRoleKey Guest = new("example.roles", "Guest");
    private static readonly EvaluationContextKey Ceremony = new("example.contexts", "Ceremony");

    [Fact]
    public void ExactEvaluationPreservesAttributionCandidateKeysAndContext()
    {
        var candidate = new Candidate("Riley");
        var context = new CeremonyContext("Summer");
        var reading = CandidateEvaluationReading<int>.Scored(4, "Available for the ceremony");
        var evaluator = new Evaluator(candidate, reading);

        var result = CandidateEvaluationOperations.Evaluate(evaluator, candidate, Guest, Ceremony, context);

        Assert.Same(candidate, result.Candidate);
        Assert.Equal(Guest, result.Role);
        Assert.Equal(Ceremony, result.ContextKey);
        Assert.Same(context, result.Context);
        Assert.Same(evaluator, result.Evaluator);
        Assert.Same(evaluator.Metadata, result.Metadata);
        Assert.Equal(evaluator.Metadata.Identity, result.Identity);
        Assert.Equal(CandidateEvaluationStatus.Evaluated, result.Status);
        Assert.Same(reading, result.Reading);
        Assert.Same(context, evaluator.ObservedContext);
        Assert.Equal(1, evaluator.Calls);
    }

    [Fact]
    public void ExactEvaluationDoesNotConsultMismatchedOrUnboundEvaluators()
    {
        var candidate = new Candidate("Riley");
        var sameValue = new Candidate("Riley");
        Assert.Equal(candidate, sameValue);
        var context = new CeremonyContext("Summer");
        var reading = CandidateEvaluationReading<int>.Approved();
        var otherCandidate = new Evaluator(sameValue, reading);
        var otherRole = new Evaluator(candidate, reading) { Role = new("example.roles", "guest") };
        var otherContext = new Evaluator(candidate, reading) { ContextKey = new("example.contexts", "ceremony") };
        var unbound = new Evaluator(null, reading);

        var cases = new[]
        {
            (otherCandidate, CandidateEvaluationStatus.CandidateMismatch),
            (otherRole, CandidateEvaluationStatus.RoleMismatch),
            (otherContext, CandidateEvaluationStatus.ContextMismatch),
            (unbound, CandidateEvaluationStatus.Unavailable)
        };
        foreach (var (evaluator, expected) in cases)
        {
            var result = CandidateEvaluationOperations.Evaluate(evaluator, candidate, Guest, Ceremony, context);
            Assert.Equal(expected, result.Status);
            Assert.Null(result.Reading);
            Assert.Equal(0, evaluator.Calls);
        }
    }

    [Fact]
    public void ScopedEvaluationRetainsConflictsAndDeduplicatesByReference()
    {
        var candidate = new Candidate("Riley");
        var context = new CeremonyContext("Summer");
        var approval = new Evaluator(candidate, CandidateEvaluationReading<int>.Approved("Invited"));
        var veto = new Evaluator(candidate, CandidateEvaluationReading<int>.Vetoed("Venue closed"), "example.venue");
        var rejection = new Evaluator(candidate, CandidateEvaluationReading<int>.Rejected("Guest list full"));
        var otherCandidate = new Evaluator(new Candidate("Riley"), CandidateEvaluationReading<int>.Approved());
        var otherRole = new Evaluator(candidate, CandidateEvaluationReading<int>.Approved()) { Role = new("example.roles", "Host") };
        var otherContext = new Evaluator(candidate, CandidateEvaluationReading<int>.Approved())
        {
            ContextKey = new("example.contexts", "Meeting")
        };
        Assert.True(approval.Equals(veto));
        Assert.Equal(approval.Metadata.Identity, rejection.Metadata.Identity);
        int enumerations = 0;

        IEnumerable<Evaluator> Scope()
        {
            enumerations++;
            yield return approval;
            yield return otherCandidate;
            yield return veto;
            yield return otherContext;
            yield return approval;
            yield return otherRole;
            yield return rejection;
        }

        var results = CandidateEvaluationOperations.Evaluate(Scope(), candidate, Guest, Ceremony, context);

        Assert.Equal(3, results.Count);
        AssertReading(approval, CandidateEvaluationVerdict.Approved, "Invited");
        AssertReading(veto, CandidateEvaluationVerdict.Vetoed, "Venue closed");
        AssertReading(rejection, CandidateEvaluationVerdict.Rejected, "Guest list full");
        Assert.Equal(1, enumerations);
        Assert.Equal(0, otherCandidate.Calls);
        Assert.Equal(0, otherRole.Calls);
        Assert.Equal(0, otherContext.Calls);

        void AssertReading(Evaluator evaluator, CandidateEvaluationVerdict verdict, string reason)
        {
            var result = Assert.Single(results, item => ReferenceEquals(evaluator, item.Evaluator));
            Assert.Equal(evaluator.Metadata.Identity, result.Identity);
            Assert.Equal(verdict, result.Reading?.Verdict);
            Assert.Equal(reason, result.Reading?.Reason);
            Assert.Equal(1, evaluator.Calls);
        }
    }

    [Fact]
    public void ScopedEvaluationReportsUnusableAttributionAndUnavailableBindingsAlongsideProviderReadings()
    {
        var candidate = new Candidate("Riley");
        var context = new CeremonyContext("Summer");
        var invalidMetadata = new Evaluator(candidate, CandidateEvaluationReading<int>.Approved())
        {
            Metadata = ContributionMetadata.Unavailable("Unreadable metadata"),
            Role = null!
        };
        var missingIdentity = new Evaluator(candidate, CandidateEvaluationReading<int>.Approved())
        {
            Metadata = new ContributionMetadata()
        };
        var unbound = new Evaluator(null, CandidateEvaluationReading<int>.Approved());
        AssertSkipped(invalidMetadata, CandidateEvaluationStatus.InvalidMetadata);
        AssertSkipped(missingIdentity, CandidateEvaluationStatus.MissingIdentity);

        var abstains = new Evaluator(candidate, CandidateEvaluationReading<int>.Abstained("Outside remit"));
        var unavailable = new Evaluator(candidate, CandidateEvaluationReading<int>.Unavailable("Schedule missing"));
        var invalid = new Evaluator(candidate, CandidateEvaluationReading<int>.Invalid("Malformed schedule"));
        Evaluator[] scope = [invalidMetadata, missingIdentity, abstains, unavailable, invalid, unbound, invalidMetadata];

        var results = CandidateEvaluationOperations.Evaluate(scope, candidate, Guest, Ceremony, context);

        Assert.Equal(6, results.Count);
        var invalidResult = AssertOutcome(invalidMetadata, CandidateEvaluationStatus.InvalidMetadata);
        Assert.Equal("Unreadable metadata", invalidResult.Metadata.LoadError);
        Assert.Null(invalidResult.Identity);
        Assert.Null(invalidResult.Reading);
        var unattributedResult = AssertOutcome(missingIdentity, CandidateEvaluationStatus.MissingIdentity);
        Assert.Null(unattributedResult.Identity);
        Assert.Null(unattributedResult.Reading);
        Assert.Null(AssertOutcome(unbound, CandidateEvaluationStatus.Unavailable).Reading);
        Assert.Equal(0, invalidMetadata.Calls);
        Assert.Equal(0, missingIdentity.Calls);
        Assert.Equal(0, unbound.Calls);
        AssertProviderReading(abstains, CandidateEvaluationStatus.Abstained, "Outside remit");
        AssertProviderReading(unavailable, CandidateEvaluationStatus.Unavailable, "Schedule missing");
        AssertProviderReading(invalid, CandidateEvaluationStatus.Invalid, "Malformed schedule");

        void AssertSkipped(Evaluator evaluator, CandidateEvaluationStatus status)
        {
            var result = CandidateEvaluationOperations.Evaluate(evaluator, candidate, Guest, Ceremony, context);
            Assert.Equal(status, result.Status);
            Assert.Null(result.Reading);
            Assert.Equal(0, evaluator.Calls);
        }

        CandidateEvaluationResult<Candidate, CeremonyContext, int> AssertOutcome(
            Evaluator evaluator, CandidateEvaluationStatus status)
        {
            var result = Assert.Single(results, item => ReferenceEquals(evaluator, item.Evaluator));
            Assert.Equal(status, result.Status);
            return result;
        }

        void AssertProviderReading(Evaluator evaluator, CandidateEvaluationStatus status, string reason)
        {
            var result = AssertOutcome(evaluator, status);
            Assert.Equal(evaluator.Metadata.Identity, result.Identity);
            var reading = Assert.IsType<CandidateEvaluationReading<int>>(result.Reading);
            Assert.Equal(reason, reading.Reason);
            Assert.Null(reading.Verdict);
            Assert.Equal(1, evaluator.Calls);
        }
    }

    [Fact]
    public void EmptyScopeProducesNoEvaluation()
    {
        var results = CandidateEvaluationOperations.Evaluate(
            Array.Empty<Evaluator>(), new Candidate("Riley"), Guest, Ceremony, new CeremonyContext("Summer"));

        Assert.Empty(results);
    }

    private sealed record Candidate(string Name);

    private sealed record CeremonyContext(string Season);

    private sealed class Evaluator : ICandidateEvaluator<Candidate, CeremonyContext, int>
    {
        private readonly CandidateEvaluationReading<int> _reading;

        public ContributionMetadata Metadata { get; init; } = new();
        public Candidate? Candidate { get; }
        public EvaluationRoleKey Role { get; init; } = Guest;
        public EvaluationContextKey ContextKey { get; init; } = Ceremony;
        public int Calls { get; private set; }
        public CeremonyContext? ObservedContext { get; private set; }

        public Evaluator(Candidate? candidate, CandidateEvaluationReading<int> reading, string owner = "example.guestlist")
        {
            Candidate = candidate;
            _reading = reading;
            Metadata.AssignIdentity(new ContributionId(owner, "ReviewGuest"));
        }

        public CandidateEvaluationReading<int> Evaluate(CeremonyContext context)
        {
            Calls++;
            ObservedContext = context;
            return _reading;
        }

        public override bool Equals(object? obj) => obj is Evaluator;
        public override int GetHashCode() => 0;
    }
}
