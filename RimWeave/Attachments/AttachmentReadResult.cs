using RimWeave.Contributions;

namespace RimWeave.Attachments;

/// <summary>Whether an attachment description could be read with attribution.</summary>
public enum AttachmentReadStatus
{
    /// <summary>The description was observed. Inspect its lifecycle state to determine availability.</summary>
    Observed,

    /// <summary>The contribution's metadata could not be loaded.</summary>
    InvalidMetadata,

    /// <summary>The provider has not assigned a contribution identity.</summary>
    MissingIdentity
}

/// <summary>A snapshot of one passive read, retaining a reference to the original contribution.</summary>
/// <remarks>
/// The description fields are populated only for an observed description. Endpoint references may
/// remain present for a non-active attachment. Read again to obtain the provider's current state.
/// </remarks>
/// <typeparam name="TSubject">The domain type of the attached subject.</typeparam>
/// <typeparam name="TSupport">The domain type of the support.</typeparam>
public sealed class AttachmentReadResult<TSubject, TSupport>
    where TSubject : class
    where TSupport : class
{
    /// <summary>The outcome of reading the description.</summary>
    public AttachmentReadStatus Status { get; }

    /// <summary>The exact provider instance.</summary>
    public IAttachment<TSubject, TSupport> Source { get; }

    /// <summary>The observed attribution.</summary>
    public ContributionId? Identity { get; }

    /// <summary>The observed attachment key.</summary>
    public AttachmentKey? Key { get; }

    /// <summary>The observed subject reference.</summary>
    public TSubject? Subject { get; }

    /// <summary>The observed support reference.</summary>
    public TSupport? Support { get; }

    /// <summary>The optional subject point.</summary>
    public AttachmentPointKey? SubjectPoint { get; }

    /// <summary>The optional support point.</summary>
    public AttachmentPointKey? SupportPoint { get; }

    /// <summary>The observed lifecycle state, or null when the description could not be read.</summary>
    public AttachmentState? State { get; }

    internal AttachmentReadResult(IAttachment<TSubject, TSupport> source, AttachmentReadStatus status)
    {
        Source = source;
        Status = status;
    }

    internal AttachmentReadResult(
        IAttachment<TSubject, TSupport> source, ContributionId identity, AttachmentKey key,
        TSubject? subject, TSupport? support, AttachmentState state,
        AttachmentPointKey? subjectPoint, AttachmentPointKey? supportPoint)
        : this(source, AttachmentReadStatus.Observed)
    {
        Identity = identity;
        Key = key;
        Subject = subject;
        Support = support;
        SubjectPoint = subjectPoint;
        SupportPoint = supportPoint;
        State = state;
    }
}
