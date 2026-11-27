namespace RimWeave.Locks;

/// <summary>The decision returned by a lock's owning provider for a targeted release request.</summary>
public enum LockReleaseDecision
{
    /// <summary>The provider accepted the request and released its own lock.</summary>
    Released,

    /// <summary>The provider refused release under its own rules without RimWeave altering any resource.</summary>
    Denied,

    /// <summary>The provider does not support the proposed means for this lock.</summary>
    UnsupportedMeans,

    /// <summary>The provider could not complete release because its target is missing or invalid.</summary>
    TargetUnavailable,

    /// <summary>The provider cannot decide release because its owning rule logic is unavailable.</summary>
    ProviderUnavailable
}
