namespace RimWeave.Equipment;

/// <summary>The state reported by an equipment contribution provider.</summary>
public enum EquipmentActionState
{
    /// <summary>The equipment currently supplies no capability or restriction for the declared key.</summary>
    Neutral = 0,

    /// <summary>The equipment contributes the declared capability.</summary>
    CapabilityProvided,

    /// <summary>The equipment contributes a restriction for the declared action.</summary>
    ActionRestricted,

    /// <summary>The current target cannot be observed.</summary>
    TargetUnavailable,

    /// <summary>The provider or its data cannot be observed.</summary>
    ProviderUnavailable
}
