namespace RimWeave.Equipment;

/// <summary>The outcome of passively reading one equipment action contribution.</summary>
public enum EquipmentReadStatus
{
    /// <summary>The equipment reports no active contribution for the requested key.</summary>
    Neutral = 0,

    /// <summary>The equipment supplies the requested capability.</summary>
    CapabilityProvided,

    /// <summary>The equipment contributes a restriction for the requested action.</summary>
    ActionRestricted,

    /// <summary>Saved metadata could not be read.</summary>
    InvalidMetadata,

    /// <summary>The source has no declared contribution identity.</summary>
    MissingIdentity,

    /// <summary>The source declares a different action or capability key.</summary>
    ActionMismatch,

    /// <summary>The source is bound to a different target instance.</summary>
    TargetMismatch,

    /// <summary>The target is detached or cannot be observed.</summary>
    TargetUnavailable,

    /// <summary>The provider or its data cannot be observed.</summary>
    ProviderUnavailable
}
