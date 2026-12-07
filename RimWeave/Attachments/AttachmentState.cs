namespace RimWeave.Attachments;

/// <summary>The observed lifecycle state of a described attachment.</summary>
public enum AttachmentState
{
    /// <summary>The provider cannot establish a valid attachment description.</summary>
    Invalid,

    /// <summary>The provider currently describes a link between available endpoints.</summary>
    Active,

    /// <summary>The link has been detached.</summary>
    Detached,

    /// <summary>The subject is missing or unavailable to the provider.</summary>
    SubjectUnavailable,

    /// <summary>The support is missing or unavailable to the provider.</summary>
    SupportUnavailable
}
