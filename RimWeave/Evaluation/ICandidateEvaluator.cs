using RimWeave.Contributions;

namespace RimWeave.Evaluation;

/// <summary>An attributed provider for passive evaluation of one candidate and role in a declared context.</summary>
/// <remarks>
/// Reading the binding and consulting the evaluator must be passive. Implementations must leave the candidate,
/// owner state and simulation randomness unchanged. The caller supplies the context and interprets each result.
/// </remarks>
/// <typeparam name="TCandidate">The domain type of the candidate, identified by reference.</typeparam>
/// <typeparam name="TContext">The type of contextual data supplied by the caller.</typeparam>
/// <typeparam name="TScore">The score representation agreed by the provider and consumer.</typeparam>
public interface ICandidateEvaluator<TCandidate, TContext, TScore> : IContribution
    where TCandidate : class
{
    /// <summary>The bound candidate instance, or null if the binding is unavailable.</summary>
    TCandidate? Candidate { get; }

    /// <summary>The role for which the provider evaluates the candidate.</summary>
    EvaluationRoleKey Role { get; }

    /// <summary>The declared kind of context accepted by this provider.</summary>
    EvaluationContextKey ContextKey { get; }

    /// <summary>Passively evaluates the bound candidate using the caller's contextual data.</summary>
    /// <param name="context">The contextual data for this evaluation.</param>
    /// <returns>A non-null reading with the provider's status, optional verdict and reason.</returns>
    CandidateEvaluationReading<TScore> Evaluate(TContext context);
}
