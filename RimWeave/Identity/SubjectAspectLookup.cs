using RimWeave.Contributions;

namespace RimWeave.Identity;

/// <summary>Finds attributed aspect references in a collection supplied by the caller.</summary>
public static class SubjectAspectLookup
{
    /// <summary>Returns all matching references in the exact subject, aspect and role context.</summary>
    /// <remarks>
    /// Repeated instances count once. Distinct in-scope references remain separate regardless of
    /// attribution, key or availability. Unreadable in-scope metadata makes the lookup incomplete.
    /// A found reference may report that its key is unavailable. The lookup does not read provider
    /// data, choose a winner, or verify that a key is still usable. Use the owning domain's thread.
    /// </remarks>
    /// <typeparam name="TSubject">The caller's subject type.</typeparam>
    /// <param name="candidates">The caller's collection of references.</param>
    /// <param name="scope">The exact scope to inspect.</param>
    /// <returns>A snapshot of valid matches and in-scope references with unreadable metadata.</returns>
    /// <exception cref="ArgumentNullException">The candidate sequence or scope is null.</exception>
    /// <exception cref="ArgumentException">The candidate sequence contains a null reference.</exception>
    public static ContributionLookupResult<SubjectAspectReference<TSubject>> Resolve<TSubject>(
        IEnumerable<SubjectAspectReference<TSubject>> candidates,
        SubjectAspectScope<TSubject> scope)
        where TSubject : class
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(scope);

        var scopedCandidates = candidates.Where(candidate =>
        {
            if (candidate is null)
                throw new ArgumentException("Candidates must not contain null references.", nameof(candidates));

            return scope.Matches(candidate.Scope);
        });

        return ContributionResolver.ResolveWhere(
            scopedCandidates, static candidate => candidate.Metadata, static (_, _) => true);
    }
}
