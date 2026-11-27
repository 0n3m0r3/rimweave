namespace RimWeave.Locks;

/// <summary>The observed outcome of a guarded lock-release request on one exact lock instance.</summary>
public enum LockReleaseStatus
{
    /// <summary>The owning provider accepted the request and the lock now reports Unlocked.</summary>
    Released,

    /// <summary>The owning provider refused release; RimWeave consumed no key or resource.</summary>
    Denied,

    /// <summary>The owning provider reported that it does not support the proposed means.</summary>
    UnsupportedMeans,

    /// <summary>The owning provider returned Released, but the lock still reports Locked.</summary>
    StillLocked,

    /// <summary>The lock was already Unlocked before the attempt; the provider was not invoked.</summary>
    AlreadyUnlocked,

    /// <summary>A release request for this exact lock instance is already in progress; the provider was not invoked again.</summary>
    AlreadyReleasing,

    /// <summary>The lock's saved metadata is unreadable; no permission was invented and the provider was not invoked.</summary>
    InvalidMetadata,

    /// <summary>The lock's declared identity is absent or differs from the request; the provider was not invoked.</summary>
    IdentityMismatch,

    /// <summary>The lock refers to a different target instance than the request; the provider was not invoked.</summary>
    TargetMismatch,

    /// <summary>The lock's target is missing, destroyed or unavailable; no release permission was invented.</summary>
    TargetUnavailable,

    /// <summary>The lock's owning provider is missing or unavailable; no release permission was invented.</summary>
    ProviderUnavailable
}

/// <summary>The observed outcome of a targeted release request against one exact lock instance.</summary>
/// <remarks>
/// Inspect <see cref="Status"/> rather than assuming release succeeded.
/// <see cref="ProviderDecision"/> is null whenever preconditions prevented invoking the provider.
/// </remarks>
/// <typeparam name="TTarget">The domain type representing the locked object or attachment.</typeparam>
/// <typeparam name="TActor">The domain type representing the actor requesting release.</typeparam>
public sealed class LockReleaseResult<TTarget, TActor>
    where TTarget : class
    where TActor : class
{
    /// <summary>The observed request outcome; only Released confirms provider acceptance and Unlocked state.</summary>
    public LockReleaseStatus Status { get; }

    /// <summary>The targeted release request evaluated by the operation.</summary>
    public LockReleaseRequest<TTarget, TActor> Request { get; }

    /// <summary>The exact lock instance evaluated by the operation.</summary>
    public ILock<TTarget, TActor> Lock { get; }

    /// <summary>The decision returned by the provider, or null when the provider was not invoked.</summary>
    public LockReleaseDecision? ProviderDecision { get; }

    /// <summary>The lock state observed when returning, or null when pre-checks stopped before reading state.</summary>
    public LockState? ObservedState { get; }

    /// <summary>The lock target observed when returning, or null when not read or unavailable.</summary>
    public TTarget? ObservedTarget { get; }

    internal LockReleaseResult(
        LockReleaseStatus status,
        LockReleaseRequest<TTarget, TActor> request,
        ILock<TTarget, TActor> lockInstance,
        LockReleaseDecision? providerDecision,
        LockState? observedState,
        TTarget? observedTarget)
    {
        Status = status;
        Request = request;
        Lock = lockInstance;
        ProviderDecision = providerDecision;
        ObservedState = observedState;
        ObservedTarget = observedTarget;
    }
}
