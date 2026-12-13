using RimWeave.Contributions;

namespace RimWeave.PresentationFallbacks;

/// <summary>The explicit set of visual resource keys available in the caller's current scope.</summary>
/// <remarks>Only supplied keys are considered available. The framework does not inspect the resources they name.</remarks>
public sealed class PresentationAvailability
{
    private readonly HashSet<string> _availableResources;

    /// <summary>Copies the available keys using case-sensitive ordinal comparison.</summary>
    /// <param name="availableResources">Resource keys supplied by the caller. An empty sequence declares none available.</param>
    /// <exception cref="ArgumentNullException">The resource sequence is null.</exception>
    /// <exception cref="ArgumentException">A resource key is invalid.</exception>
    public PresentationAvailability(IEnumerable<string> availableResources)
    {
        ArgumentNullException.ThrowIfNull(availableResources);
        _availableResources = new HashSet<string>(
            availableResources.Select(key => IdentifierRules.ValidatePart(key, nameof(availableResources))),
            StringComparer.Ordinal);
    }

    internal bool Contains(string key) => _availableResources.Contains(key);
}
