using System.Diagnostics.CodeAnalysis;

namespace RimWeave.Preferences;

/// <summary>The reading status reported by a preference provider.</summary>
public enum PreferenceReadingStatus
{
    /// <summary>The preference is unknown or undeclared in the supplied context.</summary>
    Unknown = 0,

    /// <summary>The provider explicitly exposed a value.</summary>
    Available,

    /// <summary>The provider or its underlying data is currently unavailable.</summary>
    ProviderUnavailable,

    /// <summary>The supplied context or underlying preference data is invalid for this reading.</summary>
    Invalid
}

/// <summary>An observation owned by a preference provider.</summary>
/// <typeparam name="TValue">The type of the exposed preference value.</typeparam>
public sealed class PreferenceReading<TValue>
{
    private readonly TValue? _value;

    /// <summary>An unknown or undeclared preference.</summary>
    public static PreferenceReading<TValue> Unknown { get; } = new(PreferenceReadingStatus.Unknown);

    /// <summary>A preference whose provider or underlying data is unavailable.</summary>
    public static PreferenceReading<TValue> ProviderUnavailable { get; } = new(PreferenceReadingStatus.ProviderUnavailable);

    /// <summary>A reading for invalid context or preference data.</summary>
    public static PreferenceReading<TValue> Invalid { get; } = new(PreferenceReadingStatus.Invalid);

    /// <summary>The status reported by the provider.</summary>
    public PreferenceReadingStatus Status { get; }

    private PreferenceReading(PreferenceReadingStatus status, TValue? value = default)
    {
        Status = status;
        _value = value;
    }

    /// <summary>Creates a reading with a value explicitly exposed by the provider.</summary>
    public static PreferenceReading<TValue> Available(TValue value) =>
        new(PreferenceReadingStatus.Available, value);

    /// <summary>Returns true only when the provider explicitly exposed a value.</summary>
    /// <param name="value">The exposed value on success. Ignore this parameter when the method returns false.</param>
    public bool TryGetValue([MaybeNullWhen(false)] out TValue value)
    {
        if (Status == PreferenceReadingStatus.Available)
        {
            value = _value!;
            return true;
        }

        value = default;
        return false;
    }
}
