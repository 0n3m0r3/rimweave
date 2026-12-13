using RimWeave.Contributions;

namespace RimWeave.PresentationFallbacks;

/// <summary>The relationship between a declaration and the requested visual variant.</summary>
public enum PresentationMatch
{
    /// <summary>No declared match, or no usable match when reporting the best tier.</summary>
    None,
    /// <summary>The provider explicitly offers the variant as a fallback for the request.</summary>
    DeclaredFallback,
    /// <summary>The requested key equals the candidate's variant key.</summary>
    Exact
}

/// <summary>A read-only snapshot of a candidate's match and resource availability.</summary>
public sealed class PresentationCandidateEvaluation
{
    /// <summary>The declaring provider and its local contribution key.</summary>
    public ContributionId Identity { get; }

    /// <summary>The candidate's exact variant key.</summary>
    public string Variant { get; }

    /// <summary>The explicit exclusive claim, if any, at the time of evaluation.</summary>
    public string? ExclusiveResponsibility { get; }

    /// <summary>The candidate's declared relationship to the request, independent of availability.</summary>
    public PresentationMatch DeclaredMatch { get; }

    /// <summary>Required keys absent from the availability snapshot, in ordinal order.</summary>
    public IReadOnlyList<string> MissingResources { get; }

    /// <summary>Whether the candidate matches the request and all of its required keys are available.</summary>
    public bool IsUsable => DeclaredMatch != PresentationMatch.None && MissingResources.Count == 0;

    internal PresentationCandidateEvaluation(PresentationCandidate candidate, PresentationMatch declaredMatch,
        PresentationAvailability availability)
    {
        Identity = candidate.Metadata.Identity!;
        Variant = candidate.Variant;
        ExclusiveResponsibility = candidate.Metadata.ExclusiveResponsibility;
        DeclaredMatch = declaredMatch;
        MissingResources = Array.AsReadOnly(candidate.RequiredResources.Where(key => !availability.Contains(key)).ToArray());
    }
}
