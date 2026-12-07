using RimWeave.Contributions;

namespace RimWeave.Attachments;

/// <summary>Reads provider-owned attachment descriptions on their domain's mutation thread.</summary>
public static class AttachmentOperations
{
    /// <summary>Reads an exact attachment contribution after validating its attribution.</summary>
    /// <remarks>
    /// Invalid metadata and missing identity leave the description unread. When the provider reports
    /// Active with an absent endpoint reference, the result reports that endpoint as unavailable.
    /// If both references are absent, it reports SubjectUnavailable. Provider exceptions propagate.
    /// </remarks>
    /// <typeparam name="TSubject">The domain type of the attached subject.</typeparam>
    /// <typeparam name="TSupport">The domain type of the support.</typeparam>
    /// <param name="attachment">The exact provider instance to read.</param>
    /// <returns>A snapshot of the read outcome and any observed description.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="attachment"/> is null.</exception>
    /// <exception cref="InvalidOperationException">The provider exposes null metadata, a null key or an undefined state.</exception>
    public static AttachmentReadResult<TSubject, TSupport> Read<TSubject, TSupport>(
        IAttachment<TSubject, TSupport> attachment)
        where TSubject : class
        where TSupport : class
    {
        ArgumentNullException.ThrowIfNull(attachment);

        ContributionMetadata metadata = attachment.Metadata
            ?? throw new InvalidOperationException("An attachment must expose non-null metadata.");
        if (metadata.LoadError is not null)
            return new AttachmentReadResult<TSubject, TSupport>(attachment, AttachmentReadStatus.InvalidMetadata);
        if (metadata.Identity is not { } identity)
            return new AttachmentReadResult<TSubject, TSupport>(attachment, AttachmentReadStatus.MissingIdentity);

        return ReadDescription(attachment, identity, attachment.Subject, attachment.Support);
    }

    /// <summary>Reads distinct attachment contributions in a caller-supplied scope.</summary>
    /// <remarks>
    /// The scope is enumerated once, with repeated provider references counted once. Each supplied
    /// endpoint must match by reference. An attachment missing that endpoint can still be inspected
    /// through its exact provider or by reading a scope without that endpoint filter. Unreadable
    /// metadata anywhere in the supplied scope produces an InvalidMetadata result without reading
    /// that candidate's description. Distinct matches remain separate, even when identities agree.
    /// </remarks>
    /// <typeparam name="TSubject">The domain type of the attached subject.</typeparam>
    /// <typeparam name="TSupport">The domain type of the support.</typeparam>
    /// <param name="candidates">The authoritative attachment providers selected by the caller.</param>
    /// <param name="subject">The exact subject to match, or null to leave the subject unconstrained.</param>
    /// <param name="support">The exact support to match, or null to leave the support unconstrained.</param>
    /// <returns>A read-only list of matching read outcomes and any invalid metadata results.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="candidates"/> is null.</exception>
    /// <exception cref="ArgumentException">The scope contains a null provider.</exception>
    /// <exception cref="InvalidOperationException">A provider exposes null metadata, a null key or an undefined state.</exception>
    public static IReadOnlyList<AttachmentReadResult<TSubject, TSupport>> ReadScope<TSubject, TSupport>(
        IEnumerable<IAttachment<TSubject, TSupport>> candidates,
        TSubject? subject = null,
        TSupport? support = null)
        where TSubject : class
        where TSupport : class
    {
        ArgumentNullException.ThrowIfNull(candidates);

        var readings = new List<AttachmentReadResult<TSubject, TSupport>>();
        var lookup = ContributionResolver.ResolveWhere(
            candidates, static candidate => candidate.Metadata, (candidate, metadata) =>
            {
                TSubject? observedSubject = candidate.Subject;
                if (subject is not null && !ReferenceEquals(subject, observedSubject))
                    return false;

                TSupport? observedSupport = candidate.Support;
                if (support is not null && !ReferenceEquals(support, observedSupport))
                    return false;

                readings.Add(metadata.Identity is { } identity
                    ? ReadDescription(candidate, identity, observedSubject, observedSupport)
                    : new AttachmentReadResult<TSubject, TSupport>(candidate, AttachmentReadStatus.MissingIdentity));
                return true;
            });

        foreach (var candidate in lookup.InvalidCandidates)
            readings.Add(new AttachmentReadResult<TSubject, TSupport>(candidate, AttachmentReadStatus.InvalidMetadata));

        return readings.AsReadOnly();
    }

    private static AttachmentReadResult<TSubject, TSupport> ReadDescription<TSubject, TSupport>(
        IAttachment<TSubject, TSupport> source, ContributionId identity, TSubject? subject, TSupport? support)
        where TSubject : class
        where TSupport : class
    {
        AttachmentKey key = source.Key
            ?? throw new InvalidOperationException("An attachment must expose a non-null key.");
        AttachmentState sourceState = source.State;
        AttachmentState state = sourceState switch
        {
            AttachmentState.Active when subject is null => AttachmentState.SubjectUnavailable,
            AttachmentState.Active when support is null => AttachmentState.SupportUnavailable,
            AttachmentState.Active or AttachmentState.Detached or AttachmentState.SubjectUnavailable
                or AttachmentState.SupportUnavailable or AttachmentState.Invalid => sourceState,
            _ => throw new InvalidOperationException("An attachment must expose a defined AttachmentState value.")
        };

        return new AttachmentReadResult<TSubject, TSupport>(
            source, identity, key, subject, support, state, source.SubjectPoint, source.SupportPoint);
    }
}
