using RimWeave.Contributions;

namespace RimWeave.Knowledge;

/// <summary>The explicitly reported knowledge about one fact for one observer.</summary>
/// <remarks>
/// A view is built from caller-supplied reports. It does not resolve the fact or infer any of its
/// fields. The caller owns the source collection and decides what to supply. Readings reflect
/// agreement among the supplied reports, which may be incomplete or incorrect. This API does not
/// verify attribution or enforce access to independently held facts or reports.
/// </remarks>
public sealed class KnowledgeView
{
    /// <summary>The opaque identity of the fact requested.</summary>
    public ContributionId FactId { get; }

    /// <summary>The observer requested.</summary>
    public string ObserverId { get; }

    /// <summary>A read-only list of the usable reports in scope, retaining their original attribution.</summary>
    /// <remarks>An empty list means no usable report was supplied. Report metadata remains provider-owned.</remarks>
    public IReadOnlyList<KnowledgeObservation> Observations { get; }

    /// <summary>The original load error for each unreadable report in scope.</summary>
    public IReadOnlyList<string> MetadataErrors { get; }

    private KnowledgeView(ContributionId factId, string observerId,
        ContributionLookupResult<KnowledgeObservation> lookup)
    {
        FactId = factId;
        ObserverId = observerId;
        Observations = lookup.Matches;
        MetadataErrors = Array.AsReadOnly(lookup.InvalidCandidates
            .Select(observation => observation.Metadata.LoadError!)
            .ToArray());
    }

    /// <summary>Reads caller-supplied observations for the exact fact and observer.</summary>
    /// <param name="factId">The fact identity, matched using <see cref="ContributionId"/> equality.</param>
    /// <param name="observerId">The exact, case-sensitive observer identifier.</param>
    /// <param name="observations">The reports in the caller's selected scope.</param>
    /// <returns>A view of usable reports and metadata load errors for this fact and observer.</returns>
    /// <remarks>
    /// The input is enumerated once. A repeated instance counts once. Distinct observations keep
    /// their provenance, including when they report the same value. Reports with readable metadata
    /// are usable even when identity and origin are undeclared. Metadata errors on reports about
    /// other facts or observers do not affect the view. Use the owning domain's mutation thread
    /// when the collection or metadata can change.
    /// </remarks>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    /// <exception cref="ArgumentException">The observer identifier is invalid or an observation is null.</exception>
    public static KnowledgeView Read(ContributionId factId, string observerId,
        IEnumerable<KnowledgeObservation> observations)
    {
        ArgumentNullException.ThrowIfNull(factId);
        IdentifierRules.ValidatePart(observerId, nameof(observerId));
        ArgumentNullException.ThrowIfNull(observations);

        var scoped = observations.Where(observation =>
        {
            if (observation is null)
                throw new ArgumentException("Observations must not contain null reports.", nameof(observations));

            return observation.FactId == factId && observation.ObserverId == observerId;
        });
        var lookup = ContributionResolver.ResolveWhere(scoped,
            static observation => observation.Metadata, static (_, _) => true);

        return new KnowledgeView(factId, observerId, lookup);
    }

    /// <summary>Reads the distinct reported values of an exact, case-sensitive field key.</summary>
    /// <param name="fieldKey">A nonblank field key with no surrounding whitespace.</param>
    /// <returns>A reading with the distinct values from usable reports and their status.</returns>
    /// <remarks>Unreadable metadata in scope makes every field reading invalid, even if the
    /// affected report omits the requested field. With readable metadata, a field omitted by all
    /// reports is unknown within the supplied scope.</remarks>
    /// <exception cref="ArgumentNullException"><paramref name="fieldKey"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="fieldKey"/> is blank or has surrounding whitespace.</exception>
    public KnowledgeFieldReading ReadField(string fieldKey)
    {
        IdentifierRules.ValidatePart(fieldKey, nameof(fieldKey));

        var values = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var observation in Observations)
        {
            if (observation.Fields.TryGetValue(fieldKey, out var value))
                values.Add(value);
        }

        return new KnowledgeFieldReading(values.ToArray(), MetadataErrors.Count > 0);
    }
}
