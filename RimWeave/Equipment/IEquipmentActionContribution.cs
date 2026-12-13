using RimWeave.Contributions;

namespace RimWeave.Equipment;

/// <summary>A provider-owned equipment contribution for one declared action or capability on a target.</summary>
/// <remarks>
/// The contribution describes equipment alone. The caller owns decisions involving native capabilities,
/// contextual willingness and player permissions. Reading any part of this contract must leave the target,
/// owner storage and simulation unchanged.
/// </remarks>
/// <typeparam name="TTarget">The domain type representing the inspected target.</typeparam>
public interface IEquipmentActionContribution<TTarget> : IContribution
    where TTarget : class
{
    /// <summary>The specific action or capability described by this contribution.</summary>
    EquipmentActionKey Action { get; }

    /// <summary>The current target instance, or null when it is detached or unavailable.</summary>
    TTarget? Target { get; }

    /// <summary>Passively describes the current contribution on the declared target.</summary>
    EquipmentActionState Read();
}
