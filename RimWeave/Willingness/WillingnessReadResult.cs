namespace RimWeave.Willingness;

/// <summary>The outcome of reading one willingness contribution for a requested context.</summary>
public enum WillingnessReadStatus
{
    /// <summary>The contribution's saved metadata is unavailable.</summary>
    InvalidMetadata,
    /// <summary>The contribution has no assigned provider identity.</summary>
    MissingIdentity,
    /// <summary>The extension reported that its provider is unavailable.</summary>
    ProviderUnavailable,
    /// <summary>The extension reported that its subject is unavailable.</summary>
    SubjectUnavailable,
    /// <summary>The provider's decision matches the requested context.</summary>
    Current,
    /// <summary>The provider's decision applies to a different context.</summary>
    StaleContext
}

/// <summary>The outcome for one exact willingness contribution.</summary>
/// <typeparam name="TParticipant">The reference type representing the subject and participants.</typeparam>
public sealed class WillingnessReadResult<TParticipant>
    where TParticipant : class
{
    /// <summary>The observed read outcome.</summary>
    public WillingnessReadStatus Status { get; }

    /// <summary>The exact source inspected.</summary>
    public IWillingnessContribution<TParticipant> Source { get; }

    /// <summary>The context supplied by the caller for comparison.</summary>
    public WillingnessContext<TParticipant> RequestedContext { get; }

    /// <summary>The attributed decision for <see cref="WillingnessReadStatus.Current"/> or <see cref="WillingnessReadStatus.StaleContext"/>; otherwise null.</summary>
    public WillingnessDecision<TParticipant>? Decision { get; }

    internal WillingnessReadResult(
        WillingnessReadStatus status,
        IWillingnessContribution<TParticipant> source,
        WillingnessContext<TParticipant> requestedContext,
        WillingnessDecision<TParticipant>? decision = null)
    {
        Status = status;
        Source = source;
        RequestedContext = requestedContext;
        Decision = decision;
    }
}
