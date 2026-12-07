namespace RimWeave.Evaluation;

/// <summary>The meaning expressed by one evaluator for a candidate, role and context.</summary>
public enum CandidateEvaluationVerdict
{
    /// <summary>The evaluator expresses approval.</summary>
    Approved,

    /// <summary>The evaluator explicitly rejects the candidate.</summary>
    Rejected,

    /// <summary>The evaluator explicitly expresses a veto for the caller to interpret.</summary>
    Vetoed,

    /// <summary>The evaluator supplies a score whose meaning is defined by the provider.</summary>
    Scored
}
