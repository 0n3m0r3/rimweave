using RimWeave.Contributions;

namespace RimWeave.Locks;

/// <summary>A targeted release request identifying target, lock identity, actor and proposed means.</summary>
/// <remarks>
/// Creating a request performs no lookup, authorization check or resource consumption.
/// Only the resolved lock's owning provider decides whether release is permitted.
/// </remarks>
/// <typeparam name="TTarget">The domain type representing the locked object or attachment.</typeparam>
/// <typeparam name="TActor">The domain type representing the actor requesting release.</typeparam>
public sealed class LockReleaseRequest<TTarget, TActor>
    where TTarget : class
    where TActor : class
{
    /// <summary>The exact target object or attachment whose lock is requested for release.</summary>
    public TTarget Target { get; }

    /// <summary>The owner-qualified identity of the specific lock to target.</summary>
    public ContributionId LockId { get; }

    /// <summary>The actor presenting the release request.</summary>
    public TActor Actor { get; }

    /// <summary>The key, intervention or other means proposed to the lock provider.</summary>
    public LockReleaseMeans Means { get; }

    /// <summary>Creates a targeted release request without executing or authorizing release.</summary>
    /// <param name="target">The exact target object or attachment.</param>
    /// <param name="lockId">The identity of the lock targeted on that support.</param>
    /// <param name="actor">The actor requesting release.</param>
    /// <param name="means">The release means proposed to the provider.</param>
    /// <exception cref="ArgumentNullException">Any argument is null.</exception>
    public LockReleaseRequest(TTarget target, ContributionId lockId, TActor actor, LockReleaseMeans means)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(lockId);
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(means);

        Target = target;
        LockId = lockId;
        Actor = actor;
        Means = means;
    }
}
