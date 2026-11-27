namespace RimWeave.Properties;

/// <summary>Observed outcome of reading one attributed measured property source.</summary>
public enum PropertyReadStatus
{
    /// <summary>The source reported that the property value is unknown or undeclared.</summary>
    Unknown = 0,

    /// <summary>A finite measured value with its declared scale and provider attribution was observed.</summary>
    Available,

    /// <summary>Saved metadata on the source has a load error and is treated as unavailable.</summary>
    InvalidMetadata,

    /// <summary>The source has readable metadata but no assigned provider identity, so no attributed measurement can be emitted.</summary>
    MissingIdentity,

    /// <summary>The source declares a different property key than requested.</summary>
    PropertyMismatch,

    /// <summary>The source is bound to a different target instance than requested.</summary>
    TargetMismatch,

    /// <summary>The target is missing, detached or reported unavailable.</summary>
    TargetUnavailable,

    /// <summary>The owning provider or underlying storage is unavailable.</summary>
    ProviderUnavailable
}
