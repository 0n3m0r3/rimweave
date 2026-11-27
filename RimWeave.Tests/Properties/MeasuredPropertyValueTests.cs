using System.Reflection;
using RimWeave.Contributions;
using RimWeave.Properties;
using Xunit;

namespace RimWeave.Tests.Properties;

public sealed class MeasuredPropertyValueTests
{
    private static readonly PropertyKey LengthKey = new("example.body", "length");
    private static readonly MeasurementScale Centimeters = new("example.metric", "cm");
    private static readonly ContributionId ProviderA = new("example.provider-a", "part-length");
    private static readonly ContributionId ProviderB = new("example.provider-b", "part-length");

    [Theory]
    [InlineData(-12.5d)]
    [InlineData(0d)]
    [InlineData(1.25d)]
    [InlineData(double.MaxValue)]
    [InlineData(double.MinValue)]
    public void Constructor_PreservesFiniteValuesAndMetadata(double numericValue)
    {
        var observed = new MeasuredPropertyValue(LengthKey, Centimeters, numericValue, ProviderA);

        Assert.Equal(LengthKey, observed.Property);
        Assert.Equal(Centimeters, observed.Scale);
        Assert.Equal(numericValue, observed.Value);
        Assert.Equal(ProviderA, observed.Provider);
    }

    [Fact]
    public void Constructor_NormalizesNegativeZeroToPositiveZero()
    {
        var negativeZero = new MeasuredPropertyValue(LengthKey, Centimeters, -0.0d, ProviderA);
        var positiveZero = new MeasuredPropertyValue(LengthKey, Centimeters, 0.0d, ProviderA);

        Assert.Equal(0L, BitConverter.DoubleToInt64Bits(negativeZero.Value));
        Assert.Equal(positiveZero, negativeZero);
        Assert.Equal(positiveZero.GetHashCode(), negativeZero.GetHashCode());
    }

    [Fact]
    public void Constructor_PreservesFloatValuesWithoutLoss()
    {
        const float nativeFloat = 1.375f;
        var observed = new MeasuredPropertyValue(LengthKey, Centimeters, nativeFloat, ProviderA);

        Assert.Equal((double)nativeFloat, observed.Value);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Constructor_RejectsNonFiniteValues(double invalidValue)
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new MeasuredPropertyValue(LengthKey, Centimeters, invalidValue, ProviderA));

        Assert.Equal("value", error.ParamName);
    }

    [Fact]
    public void Constructor_RejectsNullArguments()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new MeasuredPropertyValue(null!, Centimeters, 1.0d, ProviderA));
        Assert.Throws<ArgumentNullException>(() =>
            new MeasuredPropertyValue(LengthKey, null!, 1.0d, ProviderA));
        Assert.Throws<ArgumentNullException>(() =>
            new MeasuredPropertyValue(LengthKey, Centimeters, 1.0d, null!));
    }

    [Fact]
    public void Equality_DistinguishesDifferentProvidersWithSameMeasurement()
    {
        var fromA = new MeasuredPropertyValue(LengthKey, Centimeters, 10.0d, ProviderA);
        var fromB = new MeasuredPropertyValue(LengthKey, Centimeters, 10.0d, ProviderB);

        Assert.NotEqual(fromA, fromB);
    }

    [Fact]
    public void Type_DoesNotExposeImplicitOrderingOrComparableInterfaces()
    {
        Type type = typeof(MeasuredPropertyValue);

        Assert.False(typeof(IComparable).IsAssignableFrom(type));
        Assert.False(typeof(IComparable<MeasuredPropertyValue>).IsAssignableFrom(type));

        string[] forbiddenOperators =
        [
            "op_LessThan",
            "op_LessThanOrEqual",
            "op_GreaterThan",
            "op_GreaterThanOrEqual"
        ];
        foreach (string op in forbiddenOperators)
        {
            Assert.Null(type.GetMethod(op, BindingFlags.Public | BindingFlags.Static));
        }
    }
}
