using RimWeave.Contributions;

namespace RimWeave.Activities;

/// <summary>The lookup by contribution identity and the read outcome when a unique match was found.</summary>
public sealed class ScopedActivityDescriptionReadResult<TParticipant, TItem, TSupport, TLocation>
    where TParticipant : class
    where TItem : class
    where TSupport : class
    where TLocation : class
{
    /// <summary>The lookup snapshot within the supplied scope.</summary>
    public ContributionLookupResult<IActivityDescription<TParticipant, TItem, TSupport, TLocation>> Lookup { get; }

    /// <summary>The exact read outcome when <see cref="Lookup"/> found a unique match, otherwise null.</summary>
    public ActivityDescriptionReadResult<TParticipant, TItem, TSupport, TLocation>? Reading { get; }

    internal ScopedActivityDescriptionReadResult(
        ContributionLookupResult<IActivityDescription<TParticipant, TItem, TSupport, TLocation>> lookup,
        ActivityDescriptionReadResult<TParticipant, TItem, TSupport, TLocation>? reading)
    {
        Lookup = lookup;
        Reading = reading;
    }
}
