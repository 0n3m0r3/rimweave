namespace RimWeave.Locks;

/// <summary>The passive state reported by a provider-owned lock.</summary>
public enum LockState
{
    /// <summary>The lock currently holds on its declared target.</summary>
    Locked,

    /// <summary>The lock is no longer active on its target.</summary>
    Unlocked,

    /// <summary>The lock's target or support is missing, destroyed or otherwise no longer valid.</summary>
    TargetUnavailable,

    /// <summary>The lock's owning rule provider is missing, unloaded or cannot evaluate release requests.</summary>
    ProviderUnavailable
}
