namespace RimWeave.Identity;

/// <summary>The state reported by a provider for one aspect reference.</summary>
public enum SubjectAspectAvailability
{
    /// <summary>The provider does not know whether it has a reference.</summary>
    Unknown,
    /// <summary>The provider confirms that the reference is absent in this scope.</summary>
    Absent,
    /// <summary>The provider does not support this scope.</summary>
    Unsupported,
    /// <summary>The provider could not supply a reference at the time of collection.</summary>
    Unavailable,
    /// <summary>The provider supplied a reference key.</summary>
    Available
}
