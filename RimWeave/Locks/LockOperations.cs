using RimWeave.Contributions;

namespace RimWeave.Locks;

/// <summary>Routes targeted lock-release requests without owning lock state, registries or release policies.</summary>
/// <remarks>
/// Cooperating locks remain owned by their providers. Callers supply the authoritative candidate collection
/// for a target scope. Independent locks in the same scope are never invoked by a targeted request.
/// RimWeave never invents release permission when a target, provider or saved metadata is unavailable,
/// and never consumes keys or resources on behalf of an extension.
/// </remarks>
public static class LockOperations
{
    // Lock release evaluation is synchronous on the owning domain's mutation thread.
    [ThreadStatic]
    private static HashSet<object>? _releasesInProgress;

    /// <summary>Requests release of one exact lock instance after validating attribution, target, state and reentrancy.</summary>
    /// <remarks>
    /// Call on the owning domain's mutation thread. Reentrant requests for the same lock instance return
    /// <see cref="LockReleaseStatus.AlreadyReleasing"/> without invoking the provider again.
    /// Other lock instances remain independent. Provider exceptions propagate unchanged and always release
    /// the temporary reentrancy guard; no rollback is performed.
    /// </remarks>
    /// <typeparam name="TTarget">The domain type representing the locked object or attachment.</typeparam>
    /// <typeparam name="TActor">The domain type representing the actor requesting release.</typeparam>
    /// <param name="lockInstance">The exact provider-owned lock instance to target.</param>
    /// <param name="request">The release request naming target, lock identity, actor and proposed means.</param>
    /// <returns>The observed outcome; inspect <see cref="LockReleaseResult{TTarget, TActor}.Status"/> rather than assuming release.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="lockInstance"/> or <paramref name="request"/> is null.</exception>
    /// <exception cref="InvalidOperationException">The lock exposes null metadata or an undefined <see cref="LockState"/> or <see cref="LockReleaseDecision"/> value.</exception>
    public static LockReleaseResult<TTarget, TActor> RequestRelease<TTarget, TActor>(
        ILock<TTarget, TActor> lockInstance,
        LockReleaseRequest<TTarget, TActor> request)
        where TTarget : class
        where TActor : class
    {
        ArgumentNullException.ThrowIfNull(lockInstance);
        ArgumentNullException.ThrowIfNull(request);

        if (_releasesInProgress?.Contains(lockInstance) == true)
        {
            return new LockReleaseResult<TTarget, TActor>(
                LockReleaseStatus.AlreadyReleasing, request, lockInstance, null, null, null);
        }

        ContributionMetadata metadata = lockInstance.Metadata
            ?? throw new InvalidOperationException("A lock must expose non-null metadata.");
        if (metadata.LoadError is not null)
        {
            return new LockReleaseResult<TTarget, TActor>(
                LockReleaseStatus.InvalidMetadata, request, lockInstance, null, null, null);
        }

        if (metadata.Identity != request.LockId)
        {
            return new LockReleaseResult<TTarget, TActor>(
                LockReleaseStatus.IdentityMismatch, request, lockInstance, null, null, null);
        }

        return RequestReleaseValidated(lockInstance, request);
    }

    /// <summary>Resolves the unique lock matching the request identity in a caller-supplied scope and requests its release.</summary>
    /// <remarks>
    /// Uses <see cref="ContributionResolver.Resolve{T}(IEnumerable{T}, ContributionId)"/> so repeated references
    /// are counted once, distinct instances remain separate, and unreadable metadata takes precedence over matches.
    /// When lookup status is not <see cref="ContributionLookupStatus.Found"/>, no lock provider is invoked.
    /// Other locks in the supplied scope are never touched.
    /// </remarks>
    /// <typeparam name="TLock">The provider's lock type in the supplied scope.</typeparam>
    /// <typeparam name="TTarget">The domain type representing the locked object or attachment.</typeparam>
    /// <typeparam name="TActor">The domain type representing the actor requesting release.</typeparam>
    /// <param name="candidates">The authoritative locks in a target scope selected by the caller.</param>
    /// <param name="request">The release request naming target, lock identity, actor and proposed means.</param>
    /// <returns>The lookup snapshot and, when unique and readable, the targeted release outcome.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="candidates"/> or <paramref name="request"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="candidates"/> contains a null lock.</exception>
    /// <exception cref="InvalidOperationException">A candidate exposes null metadata or an undefined <see cref="LockState"/> or <see cref="LockReleaseDecision"/> value.</exception>
    public static ScopedLockReleaseResult<TLock, TTarget, TActor> RequestRelease<TLock, TTarget, TActor>(
        IEnumerable<TLock> candidates,
        LockReleaseRequest<TTarget, TActor> request)
        where TLock : class, ILock<TTarget, TActor>
        where TTarget : class
        where TActor : class
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(request);

        ContributionLookupResult<TLock> lookup = ContributionResolver.Resolve(candidates, request.LockId);
        if (lookup.Status != ContributionLookupStatus.Found)
            return new ScopedLockReleaseResult<TLock, TTarget, TActor>(lookup, null);

        TLock match = lookup.Matches[0];
        if (_releasesInProgress?.Contains(match) == true)
        {
            return new ScopedLockReleaseResult<TLock, TTarget, TActor>(
                lookup,
                new LockReleaseResult<TTarget, TActor>(
                    LockReleaseStatus.AlreadyReleasing, request, match, null, null, null));
        }

        return new ScopedLockReleaseResult<TLock, TTarget, TActor>(
            lookup,
            RequestReleaseValidated(match, request));
    }

    private static LockReleaseResult<TTarget, TActor> RequestReleaseValidated<TTarget, TActor>(
        ILock<TTarget, TActor> lockInstance,
        LockReleaseRequest<TTarget, TActor> request)
        where TTarget : class
        where TActor : class
    {
        LockState beforeState = ReadState(lockInstance);
        TTarget? beforeTarget = lockInstance.Target;

        if (beforeState == LockState.ProviderUnavailable)
        {
            return new LockReleaseResult<TTarget, TActor>(
                LockReleaseStatus.ProviderUnavailable, request, lockInstance, null, beforeState, beforeTarget);
        }

        if (beforeState == LockState.TargetUnavailable)
        {
            return new LockReleaseResult<TTarget, TActor>(
                LockReleaseStatus.TargetUnavailable, request, lockInstance, null, beforeState, beforeTarget);
        }

        if (beforeTarget is not null && !ReferenceEquals(beforeTarget, request.Target))
        {
            return new LockReleaseResult<TTarget, TActor>(
                LockReleaseStatus.TargetMismatch, request, lockInstance, null, beforeState, beforeTarget);
        }

        if (beforeState == LockState.Unlocked)
        {
            return new LockReleaseResult<TTarget, TActor>(
                LockReleaseStatus.AlreadyUnlocked, request, lockInstance, null, beforeState, beforeTarget);
        }

        if (beforeTarget is null)
        {
            return new LockReleaseResult<TTarget, TActor>(
                LockReleaseStatus.TargetUnavailable, request, lockInstance, null, beforeState, beforeTarget);
        }

        HashSet<object> inProgress = _releasesInProgress ??=
            new HashSet<object>(ReferenceEqualityComparer.Instance);
        if (!inProgress.Add(lockInstance))
        {
            return new LockReleaseResult<TTarget, TActor>(
                LockReleaseStatus.AlreadyReleasing, request, lockInstance, null, beforeState, beforeTarget);
        }

        try
        {
            LockReleaseDecision decision = lockInstance.TryRelease(request);
            ValidateDecision(decision);

            LockState afterState = ReadState(lockInstance);
            TTarget? afterTarget = lockInstance.Target;

            LockReleaseStatus status = decision switch
            {
                LockReleaseDecision.Released => afterState switch
                {
                    LockState.Unlocked => LockReleaseStatus.Released,
                    LockState.Locked => LockReleaseStatus.StillLocked,
                    LockState.TargetUnavailable => LockReleaseStatus.TargetUnavailable,
                    LockState.ProviderUnavailable => LockReleaseStatus.ProviderUnavailable,
                    _ => throw new InvalidOperationException("A lock must expose a defined LockState value.")
                },
                LockReleaseDecision.Denied => LockReleaseStatus.Denied,
                LockReleaseDecision.UnsupportedMeans => LockReleaseStatus.UnsupportedMeans,
                LockReleaseDecision.TargetUnavailable => LockReleaseStatus.TargetUnavailable,
                LockReleaseDecision.ProviderUnavailable => LockReleaseStatus.ProviderUnavailable,
                _ => throw new InvalidOperationException("A lock provider must return a defined LockReleaseDecision value.")
            };

            return new LockReleaseResult<TTarget, TActor>(
                status, request, lockInstance, decision, afterState, afterTarget);
        }
        finally
        {
            inProgress.Remove(lockInstance);
        }
    }

    private static LockState ReadState<TTarget, TActor>(ILock<TTarget, TActor> lockInstance)
        where TTarget : class
        where TActor : class
    {
        LockState state = lockInstance.State;
        if (state is not (LockState.Locked
            or LockState.Unlocked
            or LockState.TargetUnavailable
            or LockState.ProviderUnavailable))
        {
            throw new InvalidOperationException("A lock must expose a defined LockState value.");
        }

        return state;
    }

    private static void ValidateDecision(LockReleaseDecision decision)
    {
        if (decision is not (LockReleaseDecision.Released
            or LockReleaseDecision.Denied
            or LockReleaseDecision.UnsupportedMeans
            or LockReleaseDecision.TargetUnavailable
            or LockReleaseDecision.ProviderUnavailable))
        {
            throw new InvalidOperationException("A lock provider must return a defined LockReleaseDecision value.");
        }
    }
}
