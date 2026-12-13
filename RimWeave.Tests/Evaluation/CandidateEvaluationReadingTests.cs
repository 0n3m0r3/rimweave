using RimWeave.Evaluation;
using Xunit;

namespace RimWeave.Tests.Evaluation;

public class CandidateEvaluationReadingTests
{
    [Fact]
    public void NonScoredVerdictsRemainExplicit()
    {
        var readings = new[]
        {
            (CandidateEvaluationReading<int>.Approved(), CandidateEvaluationVerdict.Approved),
            (CandidateEvaluationReading<int>.Rejected(), CandidateEvaluationVerdict.Rejected),
            (CandidateEvaluationReading<int>.Vetoed(), CandidateEvaluationVerdict.Vetoed)
        };

        foreach (var (reading, verdict) in readings)
        {
            Assert.Equal(CandidateEvaluationStatus.Evaluated, reading.Status);
            Assert.Equal(verdict, reading.Verdict);
            Assert.False(reading.TryGetScore(out _));
        }
    }

    [Theory]
    [InlineData(CandidateEvaluationStatus.Abstained)]
    [InlineData(CandidateEvaluationStatus.Unavailable)]
    [InlineData(CandidateEvaluationStatus.Invalid)]
    public void MissingVerdictsRetainTheirOwnStatusAndReason(CandidateEvaluationStatus status)
    {
        const string reason = "Provider explanation";
        var reading = status switch
        {
            CandidateEvaluationStatus.Abstained => CandidateEvaluationReading<int>.Abstained(reason),
            CandidateEvaluationStatus.Unavailable => CandidateEvaluationReading<int>.Unavailable(reason),
            CandidateEvaluationStatus.Invalid => CandidateEvaluationReading<int>.Invalid(reason),
            _ => throw new ArgumentOutOfRangeException(nameof(status))
        };

        Assert.Equal(status, reading.Status);
        Assert.Equal(reason, reading.Reason);
        Assert.Null(reading.Verdict);
        Assert.False(reading.TryGetScore(out _));
    }

    [Fact]
    public void ZeroIsAScoreAndReferenceScoresArePassedThrough()
    {
        var zero = CandidateEvaluationReading<int>.Scored(0);
        Assert.Equal(CandidateEvaluationStatus.Evaluated, zero.Status);
        Assert.Equal(CandidateEvaluationVerdict.Scored, zero.Verdict);
        Assert.True(zero.TryGetScore(out int score));
        Assert.Equal(0, score);

        object token = new();
        var reference = CandidateEvaluationReading<object>.Scored(token);
        Assert.True(reference.TryGetScore(out object? observed));
        Assert.Same(token, observed);
        Assert.Throws<ArgumentNullException>(() => CandidateEvaluationReading<object?>.Scored(null));
    }
}
