using RimWeave.Contributions;

namespace RimWeave.Evaluation;

/// <summary>Consults caller-selected evaluators and preserves each provider's attributed result.</summary>
public static class CandidateEvaluationOperations
{
    /// <summary>Consults one exact evaluator for the requested candidate, role and context.</summary>
    /// <remarks>
    /// The evaluator is invoked only when metadata is readable, identity is assigned, keys match and the
    /// candidate binding matches by reference. Provider exceptions propagate unchanged.
    /// </remarks>
    /// <typeparam name="TCandidate">The domain type of the candidate, identified by reference.</typeparam>
    /// <typeparam name="TContext">The type of contextual data supplied by the caller.</typeparam>
    /// <typeparam name="TScore">The score representation agreed by the provider and consumer.</typeparam>
    /// <param name="evaluator">The exact evaluator to consult.</param>
    /// <param name="candidate">The requested candidate instance.</param>
    /// <param name="role">The requested role key.</param>
    /// <param name="contextKey">The requested context key.</param>
    /// <param name="context">The contextual data passed through to the evaluator.</param>
    /// <returns>The attributed reading or the status that prevented consultation.</returns>
    /// <exception cref="ArgumentNullException">The evaluator, candidate, role or context key is null.</exception>
    /// <exception cref="InvalidOperationException">The evaluator exposes null metadata, a null key or a null reading.</exception>
    public static CandidateEvaluationResult<TCandidate, TContext, TScore> Evaluate<TCandidate, TContext, TScore>(
        ICandidateEvaluator<TCandidate, TContext, TScore> evaluator,
        TCandidate candidate, EvaluationRoleKey role, EvaluationContextKey contextKey, TContext context)
        where TCandidate : class
    {
        ArgumentNullException.ThrowIfNull(evaluator);
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(role);
        ArgumentNullException.ThrowIfNull(contextKey);

        ContributionMetadata metadata = evaluator.Metadata
            ?? throw new InvalidOperationException("An evaluator must expose non-null metadata.");
        CandidateEvaluationStatus? blocked = metadata.LoadError is not null
            ? CandidateEvaluationStatus.InvalidMetadata
            : GetKeyMismatch(evaluator, role, contextKey);

        if (blocked is null)
        {
            TCandidate? boundCandidate = evaluator.Candidate;
            if (boundCandidate is null || ReferenceEquals(boundCandidate, candidate))
                return EvaluateMatch(evaluator, metadata, candidate, role, contextKey, context, boundCandidate);

            blocked = CandidateEvaluationStatus.CandidateMismatch;
        }

        return new(candidate, role, contextKey, context, evaluator, metadata, blocked.Value);
    }

    /// <summary>Consults all applicable evaluators in an explicit caller-supplied scope.</summary>
    /// <remarks>
    /// The resolver enumerates the scope once and deduplicates evaluator instances by reference.
    /// Each distinct matching evaluator produces its own result, even if identities coincide or verdicts conflict.
    /// An unreadable metadata entry is reported because its applicability is unknown.
    /// An unreadable or unattributed entry does not prevent other evaluators from contributing.
    /// A matching role and context with an unbound candidate reports unavailability once attribution is verified.
    /// Results carry no priority and an empty scope yields an empty list. Provider exceptions propagate unchanged.
    /// </remarks>
    /// <typeparam name="TCandidate">The domain type of the candidate, identified by reference.</typeparam>
    /// <typeparam name="TContext">The type of contextual data supplied by the caller.</typeparam>
    /// <typeparam name="TScore">The score representation agreed by the provider and consumer.</typeparam>
    /// <param name="evaluators">The authoritative evaluators supplied by the caller.</param>
    /// <param name="candidate">The requested candidate instance.</param>
    /// <param name="role">The requested role key.</param>
    /// <param name="contextKey">The requested context key.</param>
    /// <param name="context">The contextual data passed through to matching evaluators.</param>
    /// <returns>A read-only list of separate outcomes, including entries with unusable attribution.</returns>
    /// <exception cref="ArgumentNullException">The scope, candidate, role or context key is null.</exception>
    /// <exception cref="ArgumentException">The scope contains a null evaluator.</exception>
    /// <exception cref="InvalidOperationException">A scoped evaluator exposes null metadata, a null key or a null reading.</exception>
    public static IReadOnlyList<CandidateEvaluationResult<TCandidate, TContext, TScore>> Evaluate<TCandidate, TContext, TScore>(
        IEnumerable<ICandidateEvaluator<TCandidate, TContext, TScore>> evaluators,
        TCandidate candidate, EvaluationRoleKey role, EvaluationContextKey contextKey, TContext context)
        where TCandidate : class
    {
        ArgumentNullException.ThrowIfNull(evaluators);
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(role);
        ArgumentNullException.ThrowIfNull(contextKey);

        var metadataByEvaluator = new Dictionary<ICandidateEvaluator<TCandidate, TContext, TScore>, ContributionMetadata>(
            ReferenceEqualityComparer.Instance);
        var lookup = ContributionResolver.ResolveWhere(
            evaluators,
            evaluator =>
            {
                ContributionMetadata metadata = evaluator.Metadata;
                metadataByEvaluator.Add(evaluator, metadata);
                return metadata;
            },
            (evaluator, _) => GetKeyMismatch(evaluator, role, contextKey) is null);

        var results = new List<CandidateEvaluationResult<TCandidate, TContext, TScore>>();
        foreach (var evaluator in lookup.Matches)
        {
            TCandidate? boundCandidate = evaluator.Candidate;
            if (boundCandidate is null || ReferenceEquals(boundCandidate, candidate))
                results.Add(EvaluateMatch(evaluator, metadataByEvaluator[evaluator], candidate, role, contextKey, context, boundCandidate));
        }

        foreach (var evaluator in lookup.InvalidCandidates)
        {
            results.Add(new(candidate, role, contextKey, context, evaluator, metadataByEvaluator[evaluator],
                CandidateEvaluationStatus.InvalidMetadata));
        }

        return results.AsReadOnly();
    }

    private static CandidateEvaluationStatus? GetKeyMismatch<TCandidate, TContext, TScore>(
        ICandidateEvaluator<TCandidate, TContext, TScore> evaluator, EvaluationRoleKey role, EvaluationContextKey contextKey)
        where TCandidate : class
    {
        EvaluationRoleKey declaredRole = evaluator.Role
            ?? throw new InvalidOperationException("An evaluator must expose a non-null role key.");
        if (declaredRole != role)
            return CandidateEvaluationStatus.RoleMismatch;

        EvaluationContextKey declaredContext = evaluator.ContextKey
            ?? throw new InvalidOperationException("An evaluator must expose a non-null context key.");
        return declaredContext == contextKey ? null : CandidateEvaluationStatus.ContextMismatch;
    }

    private static CandidateEvaluationResult<TCandidate, TContext, TScore> EvaluateMatch<TCandidate, TContext, TScore>(
        ICandidateEvaluator<TCandidate, TContext, TScore> evaluator, ContributionMetadata metadata,
        TCandidate candidate, EvaluationRoleKey role, EvaluationContextKey contextKey, TContext context,
        TCandidate? boundCandidate)
        where TCandidate : class
    {
        if (metadata.Identity is null)
            return new(candidate, role, contextKey, context, evaluator, metadata, CandidateEvaluationStatus.MissingIdentity);

        if (boundCandidate is null)
            return new(candidate, role, contextKey, context, evaluator, metadata, CandidateEvaluationStatus.Unavailable);

        CandidateEvaluationReading<TScore> reading = evaluator.Evaluate(context)
            ?? throw new InvalidOperationException("An evaluator must return a non-null reading.");
        return new(candidate, role, contextKey, context, evaluator, metadata, reading.Status, reading);
    }
}
