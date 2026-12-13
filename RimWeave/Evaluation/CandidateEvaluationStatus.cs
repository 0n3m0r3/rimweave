namespace RimWeave.Evaluation;

/// <summary>The state reported by an evaluator or observed while attempting a consultation.</summary>
public enum CandidateEvaluationStatus
{
    /// <summary>The evaluator determined that the input or underlying data was invalid.</summary>
    Invalid = 0,

    /// <summary>The evaluator expressed a verdict.</summary>
    Evaluated,

    /// <summary>The evaluator explicitly declined to express a verdict.</summary>
    Abstained,

    /// <summary>The candidate binding, provider or data needed for an evaluation was unavailable.</summary>
    Unavailable,

    /// <summary>The contribution's metadata could not be loaded.</summary>
    InvalidMetadata,

    /// <summary>The contribution has readable metadata without an assigned identity.</summary>
    MissingIdentity,

    /// <summary>The evaluator is bound to another candidate instance.</summary>
    CandidateMismatch,

    /// <summary>The evaluator declares another role key.</summary>
    RoleMismatch,

    /// <summary>The evaluator declares another context key.</summary>
    ContextMismatch
}
