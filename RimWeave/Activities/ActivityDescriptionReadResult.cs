namespace RimWeave.Activities;

/// <summary>The outcome of reading an exact activity description.</summary>
public enum ActivityDescriptionReadStatus
{
    /// <summary>The owning provider or its description is unavailable.</summary>
    ProviderUnavailable,
    /// <summary>An attributed description was observed.</summary>
    Available,
    /// <summary>The saved attribution could not be read.</summary>
    InvalidMetadata,
    /// <summary>The provider has not assigned an identity to the description.</summary>
    MissingIdentity
}

/// <summary>The status and optional snapshot of one exact activity description.</summary>
public sealed class ActivityDescriptionReadResult<TParticipant, TItem, TSupport, TLocation>
    where TParticipant : class
    where TItem : class
    where TSupport : class
    where TLocation : class
{
    /// <summary>The exact description source that was queried.</summary>
    public IActivityDescription<TParticipant, TItem, TSupport, TLocation> Source { get; }

    /// <summary>The observed read status.</summary>
    public ActivityDescriptionReadStatus Status { get; }

    /// <summary>The snapshot when the description is available and attributed, otherwise null.</summary>
    public ActivityDescriptionSnapshot<TParticipant, TItem, TSupport, TLocation>? Description { get; }

    internal ActivityDescriptionReadResult(
        IActivityDescription<TParticipant, TItem, TSupport, TLocation> source,
        ActivityDescriptionReadStatus status,
        ActivityDescriptionSnapshot<TParticipant, TItem, TSupport, TLocation>? description)
    {
        Source = source;
        Status = status;
        Description = description;
    }
}
