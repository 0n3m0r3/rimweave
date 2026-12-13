using RimWeave.Contributions;

namespace RimWeave.PresentationFallbacks;

/// <summary>The candidates, best usable tier, and declaration conflicts observed for a request.</summary>
/// <remarks>
/// Conflict diagnostics and tier ranking are independent. The caller owns the final choice and may retain its current presentation.
/// </remarks>
public sealed class PresentationEvaluation
{
    /// <summary>All distinct declarations evaluated, in stable diagnostic order.</summary>
    public IReadOnlyList<PresentationCandidateEvaluation> Candidates { get; }

    /// <summary>The best usable tier, or <see cref="PresentationMatch.None"/> when nothing can be used.</summary>
    public PresentationMatch BestMatch { get; }

    /// <summary>Every usable candidate in the best tier. List order conveys no priority.</summary>
    public IReadOnlyList<PresentationCandidateEvaluation> BestMatches { get; }

    /// <summary>Whether more than one candidate shares the best usable tier.</summary>
    public bool IsAmbiguous => BestMatches.Count > 1;

    /// <summary>Identities declared by multiple distinct candidates in the supplied scope.</summary>
    public IReadOnlyList<ContributionId> DuplicateIdentities { get; }

    /// <summary>Exclusive keys claimed by multiple usable candidates, including across tiers.</summary>
    public IReadOnlyList<string> ConflictingExclusiveResponsibilities { get; }

    internal PresentationEvaluation(PresentationCandidateEvaluation[] candidates)
    {
        Candidates = Array.AsReadOnly(candidates);
        var usable = candidates.Where(candidate => candidate.IsUsable).ToArray();
        BestMatch = usable.Select(candidate => candidate.DeclaredMatch).DefaultIfEmpty(PresentationMatch.None).Max();
        BestMatches = Array.AsReadOnly(usable.Where(candidate => candidate.DeclaredMatch == BestMatch).ToArray());
        DuplicateIdentities = Array.AsReadOnly(candidates.GroupBy(candidate => candidate.Identity)
            .Where(group => group.Skip(1).Any()).Select(group => group.Key).ToArray());
        ConflictingExclusiveResponsibilities = Array.AsReadOnly(usable
            .Select(candidate => candidate.ExclusiveResponsibility).OfType<string>()
            .GroupBy(key => key, StringComparer.Ordinal).Where(group => group.Skip(1).Any())
            .Select(group => group.Key).Order(StringComparer.Ordinal).ToArray());
    }
}
