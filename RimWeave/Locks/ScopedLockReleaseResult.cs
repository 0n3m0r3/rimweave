using RimWeave.Contributions;

namespace RimWeave.Locks;

/// <summary>The scope lookup snapshot and, when unique, the targeted lock-release outcome.</summary>
/// <remarks>
/// <see cref="Release"/> is null unless <see cref="Lookup"/> has status <see cref="ContributionLookupStatus.Found"/>.
/// Missing, ambiguous or unreadable scoped metadata never invokes any lock provider.
/// </remarks>
/// <typeparam name="TLock">The provider's lock type retained in the lookup snapshot.</typeparam>
/// <typeparam name="TTarget">The domain type representing the locked object or attachment.</typeparam>
/// <typeparam name="TActor">The domain type representing the actor requesting release.</typeparam>
public sealed class ScopedLockReleaseResult<TLock, TTarget, TActor>
    where TLock : class, ILock<TTarget, TActor>
    where TTarget : class
    where TActor : class
{
    /// <summary>The read-only lookup snapshot observed in the caller-supplied scope before any release attempt.</summary>
    public ContributionLookupResult<TLock> Lookup { get; }

    /// <summary>The exact-instance release outcome when one readable lock matched, or null otherwise.</summary>
    public LockReleaseResult<TTarget, TActor>? Release { get; }

    internal ScopedLockReleaseResult(
        ContributionLookupResult<TLock> lookup,
        LockReleaseResult<TTarget, TActor>? release)
    {
        Lookup = lookup;
        Release = release;
    }
}
