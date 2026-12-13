using RimWeave.Contributions;

namespace RimWeave.Equipment;

/// <summary>A snapshot of one equipment contribution read, retaining the provider-owned source.</summary>
public sealed class EquipmentReadResult<TTarget> where TTarget : class
{
    /// <summary>The observed read outcome.</summary>
    public EquipmentReadStatus Status { get; }

    /// <summary>The exact target instance requested by the caller.</summary>
    public TTarget RequestedTarget { get; }

    /// <summary>The requested action or capability key.</summary>
    public EquipmentActionKey RequestedAction { get; }

    /// <summary>The exact contribution source inspected.</summary>
    public IEquipmentActionContribution<TTarget> Source { get; }

    /// <summary>The target observed on the source, or null when detached or unchecked.</summary>
    public TTarget? ObservedTarget { get; }

    /// <summary>The contribution identity captured after metadata and key validation, if declared.</summary>
    public ContributionId? Identity { get; }

    /// <summary>The declared origin captured with the identity, if available.</summary>
    public ContributionOrigin? Origin { get; }

    internal EquipmentReadResult(
        EquipmentReadStatus status,
        TTarget requestedTarget,
        EquipmentActionKey requestedAction,
        IEquipmentActionContribution<TTarget> source,
        TTarget? observedTarget = null,
        ContributionId? identity = null,
        ContributionOrigin? origin = null)
    {
        Status = status;
        RequestedTarget = requestedTarget;
        RequestedAction = requestedAction;
        Source = source;
        ObservedTarget = observedTarget;
        Identity = identity;
        Origin = origin;
    }
}
