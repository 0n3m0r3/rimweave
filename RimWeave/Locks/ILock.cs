using RimWeave.Contributions;

namespace RimWeave.Locks;

/// <summary>Represents a provider-owned lock bound to one target and its own release rules.</summary>
/// <remarks>
/// The owning extension stores lock state, persistence, keys, permissions and resource rules.
/// Reading <see cref="Target"/>, <see cref="State"/> and <see cref="IContribution.Metadata"/> must remain
/// passive and must not release the lock or consume resources.
/// </remarks>
/// <typeparam name="TTarget">The domain type representing the locked object or attachment.</typeparam>
/// <typeparam name="TActor">The domain type representing the actor requesting release.</typeparam>
public interface ILock<TTarget, TActor> : IContribution
    where TTarget : class
    where TActor : class
{
    /// <summary>The locked object or attachment, or null when no target is currently attached or available.</summary>
    TTarget? Target { get; }

    /// <summary>The lock's current passive state.</summary>
    LockState State { get; }

    /// <summary>Evaluates a targeted release request under the owning provider's rules.</summary>
    /// <param name="request">The release request naming target, lock identity, actor and proposed means.</param>
    /// <returns>The provider's decision for this lock alone.</returns>
    LockReleaseDecision TryRelease(LockReleaseRequest<TTarget, TActor> request);
}
