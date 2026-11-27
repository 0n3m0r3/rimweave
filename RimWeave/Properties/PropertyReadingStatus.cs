namespace RimWeave.Properties;

/// <summary>Outcome reported directly by a measured property source during a passive read.</summary>
public enum PropertyReadingStatus
{
    /// <summary>The property value is currently unknown or undeclared for this target.</summary>
    Unknown = 0,

    /// <summary>A finite numeric value and its declared scale are available.</summary>
    Available,

    /// <summary>The target object or part is missing, detached or no longer usable.</summary>
    TargetUnavailable,

    /// <summary>The owning provider or underlying storage cannot currently be read.</summary>
    ProviderUnavailable
}
