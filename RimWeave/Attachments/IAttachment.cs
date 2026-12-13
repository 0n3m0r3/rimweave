using RimWeave.Contributions;

namespace RimWeave.Attachments;

/// <summary>Passively describes an attributed link between a subject and a support.</summary>
/// <remarks>
/// Providers own the description and report current availability, including endpoints whose references
/// survive their destruction. All getters are passive. A description grants no reservation and applies no
/// restrictions. Connection points are optional and explicitly supplied by the provider.
/// </remarks>
/// <typeparam name="TSubject">The domain type of the attached subject.</typeparam>
/// <typeparam name="TSupport">The domain type of the support, which may be another subject.</typeparam>
public interface IAttachment<TSubject, TSupport> : IContribution
    where TSubject : class
    where TSupport : class
{
    /// <summary>The declared attachment vocabulary key.</summary>
    AttachmentKey Key { get; }

    /// <summary>The exact subject instance, if still referenced.</summary>
    TSubject? Subject { get; }

    /// <summary>The exact support instance, if still referenced.</summary>
    TSupport? Support { get; }

    /// <summary>The optional connection point on the subject.</summary>
    AttachmentPointKey? SubjectPoint { get; }

    /// <summary>The optional connection point on the support.</summary>
    AttachmentPointKey? SupportPoint { get; }

    /// <summary>The current lifecycle state. Report Active only while both endpoints are available.</summary>
    AttachmentState State { get; }
}
