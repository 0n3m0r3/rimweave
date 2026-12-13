namespace RimWeave.Willingness;

/// <summary>Availability reported by a willingness contribution.</summary>
public enum WillingnessReadingStatus
{
    /// <summary>The contribution supplied a contextual observation.</summary>
    Available,
    /// <summary>The owning provider is unavailable.</summary>
    ProviderUnavailable,
    /// <summary>The subject is unavailable.</summary>
    SubjectUnavailable
}

/// <summary>A passive observation produced by a willingness contribution.</summary>
/// <typeparam name="TParticipant">The reference type representing the subject and participants.</typeparam>
public sealed class WillingnessReading<TParticipant>
    where TParticipant : class
{
    /// <summary>A reading used when the provider is unavailable.</summary>
    public static WillingnessReading<TParticipant> ProviderUnavailable { get; } =
        new(WillingnessReadingStatus.ProviderUnavailable, null, WillingnessStance.Unknown, WithdrawalState.None, []);

    /// <summary>A reading used when the subject is unavailable.</summary>
    public static WillingnessReading<TParticipant> SubjectUnavailable { get; } =
        new(WillingnessReadingStatus.SubjectUnavailable, null, WillingnessStance.Unknown, WithdrawalState.None, []);

    /// <summary>Whether the extension supplied a contextual observation.</summary>
    public WillingnessReadingStatus Status { get; }

    /// <summary>The exact context of the observation, or null when unavailable.</summary>
    public WillingnessContext<TParticipant>? Context { get; }

    /// <summary>The stance declared for the context when available.</summary>
    public WillingnessStance Stance { get; }

    /// <summary>The withdrawal state declared for the context when available.</summary>
    public WithdrawalState Withdrawal { get; }

    /// <summary>The boundaries declared by the provider for the context.</summary>
    public IReadOnlyList<WillingnessBoundaryKey> Boundaries { get; }

    private WillingnessReading(
        WillingnessReadingStatus status,
        WillingnessContext<TParticipant>? context,
        WillingnessStance stance,
        WithdrawalState withdrawal,
        IReadOnlyList<WillingnessBoundaryKey> boundaries)
    {
        Status = status;
        Context = context;
        Stance = stance;
        Withdrawal = withdrawal;
        Boundaries = boundaries;
    }

    /// <summary>Creates an observation for the exact context evaluated by the extension.</summary>
    /// <param name="context">The context to which the observation applies.</param>
    /// <param name="stance">The stance declared by the extension.</param>
    /// <param name="withdrawal">The independently reported withdrawal state.</param>
    /// <param name="boundaries">The declared boundaries, or null when none were supplied.</param>
    /// <returns>An available observation with a read-only snapshot of the declared boundaries.</returns>
    /// <exception cref="ArgumentNullException">The context is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The stance or withdrawal state is undefined.</exception>
    /// <exception cref="ArgumentException">The boundaries contain a null entry.</exception>
    public static WillingnessReading<TParticipant> Available(
        WillingnessContext<TParticipant> context,
        WillingnessStance stance,
        WithdrawalState withdrawal = WithdrawalState.None,
        IEnumerable<WillingnessBoundaryKey>? boundaries = null)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!Enum.IsDefined(stance))
            throw new ArgumentOutOfRangeException(nameof(stance));
        if (!Enum.IsDefined(withdrawal))
            throw new ArgumentOutOfRangeException(nameof(withdrawal));

        WillingnessBoundaryKey[] snapshot = boundaries?.ToArray() ?? [];
        if (Array.Exists(snapshot, static boundary => boundary is null))
            throw new ArgumentException("Boundaries must not contain null entries.", nameof(boundaries));

        return new WillingnessReading<TParticipant>(
            WillingnessReadingStatus.Available, context, stance, withdrawal, Array.AsReadOnly(snapshot));
    }
}
