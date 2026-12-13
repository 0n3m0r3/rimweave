using RimWeave.Contributions;

namespace RimWeave.Activities;

/// <summary>The observed participant matches and candidates whose participation could not be established.</summary>
public sealed class ActivityParticipantLookupResult<TDescription> where TDescription : class, IContribution
{
    /// <summary>Attributed, available matches and candidates with unreadable metadata.</summary>
    /// <remarks>The status reports the number of observed matches or invalid metadata. Inspect both issue lists for other incomplete candidates.</remarks>
    public ContributionLookupResult<TDescription> Lookup { get; }

    /// <summary>Candidates with readable metadata but no assigned identity.</summary>
    public IReadOnlyList<TDescription> MissingIdentityCandidates { get; }

    /// <summary>Attributed candidates whose providers could not supply a description.</summary>
    public IReadOnlyList<TDescription> UnavailableCandidates { get; }

    internal ActivityParticipantLookupResult(
        ContributionLookupResult<TDescription> lookup,
        List<TDescription> missingIdentityCandidates,
        List<TDescription> unavailableCandidates)
    {
        Lookup = lookup;
        MissingIdentityCandidates = missingIdentityCandidates.AsReadOnly();
        UnavailableCandidates = unavailableCandidates.AsReadOnly();
    }
}
