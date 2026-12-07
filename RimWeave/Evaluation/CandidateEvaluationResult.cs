using RimWeave.Contributions;

namespace RimWeave.Evaluation;

/// <summary>The outcome of consulting one evaluator for the requested candidate, role and context.</summary>
/// <typeparam name="TCandidate">The domain type of the candidate, identified by reference.</typeparam>
/// <typeparam name="TContext">The type of contextual data supplied by the caller.</typeparam>
/// <typeparam name="TScore">The score representation agreed by the provider and consumer.</typeparam>
public sealed class CandidateEvaluationResult<TCandidate, TContext, TScore>
    where TCandidate : class
{
    /// <summary>The exact candidate requested by the caller.</summary>
    public TCandidate Candidate { get; }

    /// <summary>The requested role key.</summary>
    public EvaluationRoleKey Role { get; }

    /// <summary>The requested context key.</summary>
    public EvaluationContextKey ContextKey { get; }

    /// <summary>The contextual data supplied by the caller.</summary>
    public TContext Context { get; }

    /// <summary>The exact evaluator inspected.</summary>
    public ICandidateEvaluator<TCandidate, TContext, TScore> Evaluator { get; }

    /// <summary>The provider's metadata observed during consultation.</summary>
    public ContributionMetadata Metadata { get; }

    /// <summary>The contribution identity observed during consultation, if available.</summary>
    public ContributionId? Identity { get; }

    /// <summary>The status of the consultation.</summary>
    public CandidateEvaluationStatus Status { get; }

    /// <summary>The provider's reading and reason, or null when the evaluator was not invoked.</summary>
    public CandidateEvaluationReading<TScore>? Reading { get; }

    internal CandidateEvaluationResult(
        TCandidate candidate, EvaluationRoleKey role, EvaluationContextKey contextKey, TContext context,
        ICandidateEvaluator<TCandidate, TContext, TScore> evaluator, ContributionMetadata metadata,
        CandidateEvaluationStatus status, CandidateEvaluationReading<TScore>? reading = null)
    {
        Candidate = candidate;
        Role = role;
        ContextKey = contextKey;
        Context = context;
        Evaluator = evaluator;
        Metadata = metadata;
        Identity = metadata.Identity;
        Status = status;
        Reading = reading;
    }
}
