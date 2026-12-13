using RimWeave.Contributions;

namespace RimWeave.ApparelPresentation;

/// <summary>Selects presentation requests from consumer-owned collections.</summary>
public static class ApparelPresentationQueries
{
    /// <summary>Finds the requests belonging to one owner's activity instance for end or interruption cleanup.</summary>
    /// <param name="requests">The consumer's active requests, enumerated once.</param>
    /// <param name="ownerId">The provider identifier, normalized as in <see cref="ContributionId"/>.</param>
    /// <param name="activityId">The exact, case-sensitive identifier of the activity instance.</param>
    /// <returns>A read-only snapshot of all matching entries in input order, empty when none match.</returns>
    /// <exception cref="ArgumentException">An argument is null, an identifier is invalid, or the sequence contains a null request.</exception>
    /// <remarks>
    /// Matching depends only on owner and activity, even if a wearer or item is no longer available.
    /// Requests sharing a target or effect are retained without assigning precedence.
    /// The consumer owns storage, lifecycle notifications, removal and any reevaluation of presentation
    /// using the remaining requests and current equipment state. This query only selects entries.
    /// </remarks>
    public static IReadOnlyList<ApparelPresentationRequest> SelectForActivity(
        IEnumerable<ApparelPresentationRequest> requests, string ownerId, string activityId)
    {
        ArgumentNullException.ThrowIfNull(requests);
        ownerId = IdentifierRules.NormalizeNamespace(ownerId, nameof(ownerId));
        IdentifierRules.ValidatePart(activityId, nameof(activityId));

        var matches = new List<ApparelPresentationRequest>();
        foreach (var request in requests)
        {
            if (request is null)
                throw new ArgumentException("Requests must not contain null entries.", nameof(requests));

            if (request.Identity.OwnerId == ownerId && request.ActivityId == activityId)
                matches.Add(request);
        }

        return matches.AsReadOnly();
    }
}
