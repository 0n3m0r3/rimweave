namespace RimWeave.Locks;

/// <summary>Describes a proposed release means independently of any key catalog or permission system.</summary>
/// <remarks>
/// Reference is an optional, opaque value supplied and interpreted by cooperating providers.
/// It is preserved verbatim and never resolved, validated for existence or consumed by RimWeave.
/// </remarks>
public sealed record LockReleaseMeans
{
    /// <summary>The extensible means type proposed to the lock provider.</summary>
    public LockReleaseMeansType Type { get; }

    /// <summary>An optional provider-defined reference preserved verbatim and never consumed here.</summary>
    public string? Reference { get; }

    /// <summary>Creates an immutable release-means description without mutating or consuming any resource.</summary>
    /// <param name="type">The declared release-means type.</param>
    /// <param name="reference">An optional nonblank reference with no surrounding whitespace.</param>
    /// <exception cref="ArgumentNullException"><paramref name="type"/> is null.</exception>
    /// <exception cref="ArgumentException">A supplied reference is blank or has surrounding whitespace.</exception>
    public LockReleaseMeans(LockReleaseMeansType type, string? reference = null)
    {
        ArgumentNullException.ThrowIfNull(type);

        if (reference is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(reference);
            if (reference != reference.Trim())
                throw new ArgumentException("References must not have surrounding whitespace.", nameof(reference));
        }

        Type = type;
        Reference = reference;
    }
}
