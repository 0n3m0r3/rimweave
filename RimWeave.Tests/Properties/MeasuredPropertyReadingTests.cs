using RimWeave.Properties;
using Xunit;

namespace RimWeave.Tests.Properties;

public sealed class MeasuredPropertyReadingTests
{
    private static readonly MeasurementScale Centimeters = new("example.metric", "cm");

    [Fact]
    public void Available_PairsFiniteValueAndScaleAndNormalizesNegativeZero()
    {
        var reading = MeasuredPropertyReading.Available(14.5d, Centimeters);
        var zeroReading = MeasuredPropertyReading.Available(-0.0d, Centimeters);

        Assert.Equal(PropertyReadingStatus.Available, reading.Status);
        Assert.Equal(14.5d, reading.Value);
        Assert.Equal(Centimeters, reading.Scale);

        Assert.Equal(PropertyReadingStatus.Available, zeroReading.Status);
        Assert.True(zeroReading.Value.HasValue);
        Assert.Equal(0L, BitConverter.DoubleToInt64Bits(zeroReading.Value.Value));
    }

    [Fact]
    public void NonAvailableReadings_ExposeNullValueAndNullScale()
    {
        Assert.Equal(PropertyReadingStatus.Unknown, default(PropertyReadingStatus));
        Assert.Equal(PropertyReadStatus.Unknown, default(PropertyReadStatus));

        Assert.Equal(PropertyReadingStatus.Unknown, MeasuredPropertyReading.Unknown.Status);
        Assert.Null(MeasuredPropertyReading.Unknown.Value);
        Assert.Null(MeasuredPropertyReading.Unknown.Scale);

        Assert.Equal(PropertyReadingStatus.TargetUnavailable, MeasuredPropertyReading.TargetUnavailable.Status);
        Assert.Null(MeasuredPropertyReading.TargetUnavailable.Value);
        Assert.Null(MeasuredPropertyReading.TargetUnavailable.Scale);

        Assert.Equal(PropertyReadingStatus.ProviderUnavailable, MeasuredPropertyReading.ProviderUnavailable.Status);
        Assert.Null(MeasuredPropertyReading.ProviderUnavailable.Value);
        Assert.Null(MeasuredPropertyReading.ProviderUnavailable.Scale);
    }

    [Fact]
    public void Available_RejectsNullScale()
    {
        var error = Assert.Throws<ArgumentNullException>(() =>
            MeasuredPropertyReading.Available(1.0d, null!));

        Assert.Equal("scale", error.ParamName);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Available_RejectsNonFiniteValues(double invalidValue)
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() =>
            MeasuredPropertyReading.Available(invalidValue, Centimeters));

        Assert.Equal("value", error.ParamName);
    }
}
