using RimWeave.Contributions;

namespace RimWeave.History;

/// <summary>An immutable snapshot of a fact as supplied by a history provider.</summary>
/// <remarks>
/// Construction copies the supplied collections in order. The entry can then be read concurrently.
/// The provider supplies the full set of roles visible in this entry. RimWeave neither resolves
/// references nor infers actors, observations or outcomes. Storage and presentation belong to the consumer.
/// </remarks>
public sealed class HistoryEntry
{
    /// <summary>The provider's attributed fact identifier.</summary>
    public ContributionId Fact { get; }

    /// <summary>The declared origin, or null when the provider supplied none.</summary>
    public ContributionOrigin? Origin { get; }

    /// <summary>The declared context, or null when the provider supplied none.</summary>
    public HistoryContext? Context { get; }

    /// <summary>The provider's opaque observer reference, or null for a fact without a declared observer.</summary>
    public string? ObserverReference { get; }

    /// <summary>The supplied participants and their roles, in the order supplied.</summary>
    public IReadOnlyList<HistoryParticipant> Participants { get; }

    /// <summary>The supplied outcomes, in the order supplied. An empty list means no outcomes were supplied.</summary>
    public IReadOnlyList<HistoryOutcome> Outcomes { get; }

    /// <summary>The source key, or null when the origin carries no source reference.</summary>
    public HistorySourceKey? SourceKey { get; }

    /// <summary>Captures the supplied fields without publishing or applying the fact.</summary>
    /// <param name="fact">The owner's fact identifier.</param>
    /// <param name="origin">The optional origin, with its source reference when available.</param>
    /// <param name="context">The optional time and context reference.</param>
    /// <param name="observerReference">An optional nonblank reference with no surrounding whitespace.</param>
    /// <param name="participants">The participants and roles supplied for this view, if any.</param>
    /// <param name="outcomes">The outcomes supplied for this view, if any.</param>
    /// <exception cref="ArgumentNullException"><paramref name="fact"/> is null.</exception>
    /// <exception cref="ArgumentException">The observer reference is invalid or a collection contains a null element.</exception>
    public HistoryEntry(
        ContributionId fact,
        ContributionOrigin? origin = null,
        HistoryContext? context = null,
        string? observerReference = null,
        IEnumerable<HistoryParticipant>? participants = null,
        IEnumerable<HistoryOutcome>? outcomes = null)
    {
        ArgumentNullException.ThrowIfNull(fact);
        if (observerReference is not null)
            IdentifierRules.ValidatePart(observerReference, nameof(observerReference));

        Fact = fact;
        Origin = origin;
        Context = context;
        ObserverReference = observerReference;
        Participants = Snapshot(participants, nameof(participants));
        Outcomes = Snapshot(outcomes, nameof(outcomes));
        if (origin?.SourceReference is { } sourceReference)
            SourceKey = new HistorySourceKey(fact, sourceReference, observerReference);
    }

    private static IReadOnlyList<T> Snapshot<T>(IEnumerable<T>? values, string parameterName) where T : class
    {
        if (values is null)
            return Array.Empty<T>();

        var snapshot = values.ToArray();
        if (Array.Exists(snapshot, value => value is null))
            throw new ArgumentException("The collection must not contain null elements.", parameterName);

        return Array.AsReadOnly(snapshot);
    }
}
