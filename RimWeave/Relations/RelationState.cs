namespace RimWeave.Relations;

/// <summary>The passive state of a provider-owned directed relation.</summary>
public enum RelationState
{
    /// <summary>The provider currently declares the link inactive.</summary>
    Inactive,

    /// <summary>The provider currently declares the link active.</summary>
    Active,

    /// <summary>One or both participants are unavailable.</summary>
    ParticipantUnavailable,

    /// <summary>The provider or its underlying storage is unavailable.</summary>
    ProviderUnavailable
}
