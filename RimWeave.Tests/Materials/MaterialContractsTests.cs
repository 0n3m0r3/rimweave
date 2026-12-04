using RimWeave.Materials;
using RimWeave.Properties;
using Xunit;

namespace RimWeave.Tests.Materials;

public class MaterialContractsTests
{
    [Fact]
    public void MaterialKey_NormalizesNamespaceAndPreservesCaseSensitiveLocalName()
    {
        var key = new MaterialKey("Provider.I", "Fermented Resin");

        Assert.Equal("provider.i", key.NamespaceId);
        Assert.Equal("Fermented Resin", key.LocalId);
        Assert.Equal(new MaterialKey("provider.i", "Fermented Resin"), key);
        Assert.NotEqual(new MaterialKey("Provider.I", "fermented resin"), key);
        Assert.NotEqual(new MaterialKey("Other", "Fermented Resin"), key);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(" padded")]
    [InlineData("padded ")]
    public void MaterialKey_RejectsInvalidIdentifierParts(string? part)
    {
        Assert.ThrowsAny<ArgumentException>(() => new MaterialKey(part!, "Material"));
        Assert.ThrowsAny<ArgumentException>(() => new MaterialKey("provider", part!));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(-double.Epsilon)]
    public void Quantity_RejectsNonfiniteAndNegativeValues(double value)
    {
        var material = new MaterialKey("provider", "Resin");
        var scale = new MeasurementScale("provider", "Grams");

        Assert.Throws<ArgumentOutOfRangeException>(() => new MaterialQuantity(material, scale, value));
    }

    [Fact]
    public void Quantity_RequiresMaterialAndScaleAndNormalizesNegativeZero()
    {
        var material = new MaterialKey("provider", "Resin");
        var scale = new MeasurementScale("provider", "Grams");
        var quantity = new MaterialQuantity(material, scale, -0.0d);

        Assert.Same(material, quantity.Material);
        Assert.Same(scale, quantity.Scale);
        Assert.Equal(0L, BitConverter.DoubleToInt64Bits(quantity.Value));
        Assert.Throws<ArgumentNullException>(() => new MaterialQuantity(material, null!, 0d));
        Assert.Throws<ArgumentNullException>(() => new MaterialQuantity(null!, scale, 0d));
    }

    [Fact]
    public void Compare_OrdersOnlyQuantitiesWithTheSameMaterialAndScale()
    {
        var material = new MaterialKey("provider", "Resin");
        var scale = new MeasurementScale("provider", "Grams");
        var left = new MaterialQuantity(material, scale, 1d);
        var equal = new MaterialQuantity(
            new MaterialKey("Provider", "Resin"), new MeasurementScale("Provider", "Grams"), 1d);
        var more = new MaterialQuantity(material, scale, 2d);
        var kilograms = new MeasurementScale("provider", "Kilograms");

        Assert.Equal(MaterialComparisonStatus.Equal, MaterialOperations.Compare(left, equal));
        Assert.Equal(MaterialComparisonStatus.LessThan, MaterialOperations.Compare(left, more));
        Assert.Equal(MaterialComparisonStatus.GreaterThan, MaterialOperations.Compare(more, left));
        Assert.Equal(MaterialComparisonStatus.IncompatibleScale,
            MaterialOperations.Compare(left, new MaterialQuantity(material, kilograms, 0.001d)));
        Assert.Equal(MaterialComparisonStatus.IncompatibleMaterial,
            MaterialOperations.Compare(left, new MaterialQuantity(new MaterialKey("provider", "resin"), kilograms, 1d)));
    }

    [Fact]
    public void Provenance_DistinguishesKnownMultipleAndUnknownAndSnapshotsReferences()
    {
        string[] references = ["Lot-A/5", "Lot-B/10"];
        MaterialProvenance mixture = MaterialProvenance.Multiple(references);
        references[0] = "Changed";
        MaterialProvenance known = MaterialProvenance.Known("Lot-A/5");
        MaterialProvenance mixtureWithoutReferences = MaterialProvenance.Multiple();

        Assert.Equal(MaterialProvenanceKind.Known, known.Kind);
        Assert.Equal(["Lot-A/5"], known.SourceReferences);
        Assert.Equal(MaterialProvenanceKind.Multiple, mixture.Kind);
        Assert.Equal(["Lot-A/5", "Lot-B/10"], mixture.SourceReferences);
        Assert.Throws<NotSupportedException>(() => ((IList<string>)mixture.SourceReferences)[0] = "Changed");
        Assert.Equal(MaterialProvenanceKind.Multiple, mixtureWithoutReferences.Kind);
        Assert.Empty(mixtureWithoutReferences.SourceReferences);
        Assert.Equal(MaterialProvenanceKind.Unknown, MaterialProvenance.Unknown.Kind);
        Assert.Empty(MaterialProvenance.Unknown.SourceReferences);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    [InlineData(" padded ")]
    public void Provenance_RejectsInvalidReferences(string? reference)
    {
        Assert.ThrowsAny<ArgumentException>(() => MaterialProvenance.Known(reference!));
        Assert.ThrowsAny<ArgumentException>(() => MaterialProvenance.Multiple("Lot-A", reference!));
    }
}
