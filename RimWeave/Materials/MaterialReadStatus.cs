namespace RimWeave.Materials;

/// <summary>Outcome of a passive read of an exact material description.</summary>
public enum MaterialReadStatus
{
    /// <summary>An attributed quantity and provenance were observed.</summary>
    Available,

    /// <summary>The description's saved contribution metadata could not be loaded.</summary>
    InvalidMetadata,

    /// <summary>The description has no contribution identity.</summary>
    MissingIdentity,

    /// <summary>The declared or observed material key differs from the requested material.</summary>
    MaterialMismatch,

    /// <summary>The linked source is a different instance from the one requested.</summary>
    SourceMismatch,

    /// <summary>A source required by the caller or the description is unavailable.</summary>
    SourceUnavailable,

    /// <summary>The description's provider is unavailable.</summary>
    ProviderUnavailable
}
