using System.Collections.ObjectModel;
using RimWeave.Contributions;

namespace RimWeave.Knowledge;

internal static class KnowledgeFields
{
    internal static IReadOnlyDictionary<string, string> Snapshot(
        IEnumerable<KeyValuePair<string, string>> fields)
    {
        ArgumentNullException.ThrowIfNull(fields);

        var snapshot = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (key, value) in fields)
        {
            IdentifierRules.ValidatePart(key, nameof(fields));
            IdentifierRules.ValidatePart(value, nameof(fields));
            if (!snapshot.TryAdd(key, value))
                throw new ArgumentException("Each field key may occur only once.", nameof(fields));
        }

        return new ReadOnlyDictionary<string, string>(snapshot);
    }
}
