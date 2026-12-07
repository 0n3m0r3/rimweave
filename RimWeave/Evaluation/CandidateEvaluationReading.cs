using System.Diagnostics.CodeAnalysis;

namespace RimWeave.Evaluation;

/// <summary>A passive reading with an explicit status and an optional provider-supplied reason.</summary>
/// <typeparam name="TScore">The score representation agreed by the provider and consumer.</typeparam>
public sealed class CandidateEvaluationReading<TScore>
{
    private readonly TScore? _score;

    /// <summary>The state reported by the evaluator.</summary>
    public CandidateEvaluationStatus Status { get; }

    /// <summary>The expressed verdict when evaluated, or null when the provider expressed none.</summary>
    public CandidateEvaluationVerdict? Verdict { get; }

    /// <summary>The optional reason supplied by the evaluator for this reading.</summary>
    public string? Reason { get; }

    private CandidateEvaluationReading(
        CandidateEvaluationStatus status, CandidateEvaluationVerdict? verdict, TScore? score, string? reason)
    {
        Status = status;
        Verdict = verdict;
        _score = score;
        Reason = reason;
    }

    /// <summary>Creates a reading expressing approval.</summary>
    public static CandidateEvaluationReading<TScore> Approved(string? reason = null) =>
        new(CandidateEvaluationStatus.Evaluated, CandidateEvaluationVerdict.Approved, default, reason);

    /// <summary>Creates a reading expressing rejection.</summary>
    public static CandidateEvaluationReading<TScore> Rejected(string? reason = null) =>
        new(CandidateEvaluationStatus.Evaluated, CandidateEvaluationVerdict.Rejected, default, reason);

    /// <summary>Creates a reading expressing a veto.</summary>
    public static CandidateEvaluationReading<TScore> Vetoed(string? reason = null) =>
        new(CandidateEvaluationStatus.Evaluated, CandidateEvaluationVerdict.Vetoed, default, reason);

    /// <summary>Creates a reading with a score interpreted according to the provider's contract.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="score"/> is null.</exception>
    public static CandidateEvaluationReading<TScore> Scored(TScore score, string? reason = null)
    {
        ArgumentNullException.ThrowIfNull(score);
        return new(CandidateEvaluationStatus.Evaluated, CandidateEvaluationVerdict.Scored, score, reason);
    }

    /// <summary>Creates a reading expressing abstention.</summary>
    public static CandidateEvaluationReading<TScore> Abstained(string? reason = null) =>
        new(CandidateEvaluationStatus.Abstained, null, default, reason);

    /// <summary>Creates a reading indicating that required data was unavailable.</summary>
    public static CandidateEvaluationReading<TScore> Unavailable(string? reason = null) =>
        new(CandidateEvaluationStatus.Unavailable, null, default, reason);

    /// <summary>Creates a reading indicating that the input or underlying data was invalid.</summary>
    public static CandidateEvaluationReading<TScore> Invalid(string? reason = null) =>
        new(CandidateEvaluationStatus.Invalid, null, default, reason);

    /// <summary>Gets the supplied score if the reading has a scored verdict.</summary>
    /// <param name="score">The provider's score on success. Disregard this output when the method returns false.</param>
    /// <returns>Whether the provider supplied a score.</returns>
    public bool TryGetScore([MaybeNullWhen(false)] out TScore score)
    {
        if (Verdict == CandidateEvaluationVerdict.Scored && _score is not null)
        {
            score = _score;
            return true;
        }

        score = default;
        return false;
    }
}
