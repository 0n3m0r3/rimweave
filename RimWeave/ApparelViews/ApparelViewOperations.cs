namespace RimWeave.ApparelViews;

/// <summary>Reads caller-supplied apparel view declarations without owning their storage.</summary>
public static class ApparelViewOperations
{
    /// <summary>Reports the declarations and any conflicts for one garment, target, context and zone.</summary>
    /// <remarks>
    /// Candidates are enumerated once. The result retains matching contributions in encounter order,
    /// with each instance included once. Distinct contributions remain separate even when their
    /// source identities match. A conflict does not select a winner.
    /// Use native reads for what is equipped. This result describes supplied claims without observing
    /// the renderer, computing armor or mutating equipment.
    /// </remarks>
    /// <typeparam name="TApparel">The caller's garment type.</typeparam>
    /// <typeparam name="TTarget">The caller's target type.</typeparam>
    /// <param name="candidates">The contribution collection supplied by the caller.</param>
    /// <param name="scope">The exact scope to inspect.</param>
    /// <returns>A snapshot reporting each dimension independently.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="candidates"/> or <paramref name="scope"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="candidates"/> contains a null contribution.</exception>
    public static ApparelViewResult<TApparel, TTarget> Read<TApparel, TTarget>(
        IEnumerable<ApparelViewContribution<TApparel, TTarget>> candidates,
        ApparelViewScope<TApparel, TTarget> scope)
        where TApparel : class
        where TTarget : class
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(scope);

        var matches = new List<ApparelViewContribution<TApparel, TTarget>>();
        var seen = new HashSet<ApparelViewContribution<TApparel, TTarget>>(ReferenceEqualityComparer.Instance);
        var visibility = ApparelViewStatus.Unspecified;
        var coverage = ApparelViewStatus.Unspecified;
        var protection = ApparelViewStatus.Unspecified;
        foreach (var candidate in candidates)
        {
            if (candidate is null)
                throw new ArgumentException("Candidates must not contain null contributions.", nameof(candidates));

            if (!scope.Matches(candidate.Scope) || !seen.Add(candidate))
                continue;

            matches.Add(candidate);
            visibility = Observe(visibility, candidate.Visible);
            coverage = Observe(coverage, candidate.Covers);
            protection = Observe(protection, candidate.Protects);
        }

        return new ApparelViewResult<TApparel, TTarget>(scope, matches, visibility, coverage, protection);
    }

    private static ApparelViewStatus Observe(ApparelViewStatus current, bool? value)
    {
        if (value is null)
            return current;

        var declared = value.Value ? ApparelViewStatus.Yes : ApparelViewStatus.No;
        if (current == ApparelViewStatus.Unspecified || current == declared)
            return declared;

        return ApparelViewStatus.Conflict;
    }
}
