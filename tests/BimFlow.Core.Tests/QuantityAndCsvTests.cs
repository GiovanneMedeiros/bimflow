using System.Globalization;
using BimFlow.Core.Export;
using BimFlow.Core.Quantities;
using BimFlow.Core.Validation;
using static BimFlow.Core.Tests.TestData;

namespace BimFlow.Core.Tests;

public class QuantityAndCsvTests
{
    [Fact]
    public void Aggregates_by_category_type_and_level()
    {
        var rows = QuantityAggregator.Aggregate(
        [
            Wall(area: 10.004, volume: 1.5),
            Wall(area: 5, volume: 0.75),
            Wall(area: 8, level: "Superior"),
            Door("P01"),
        ]);

        var terreo = Assert.Single(rows, r => r.Category == "Paredes" && r.Level == "Térreo");
        Assert.Equal(2, terreo.Count);
        Assert.Equal(15.0, terreo.AreaM2);
        Assert.Equal(2.25, terreo.VolumeM3);
        Assert.Equal(3, rows.Count);
    }

    [Fact]
    public void Missing_type_and_level_get_placeholders()
    {
        var element = Wall() with { TypeName = null, Level = " " };
        var row = Assert.Single(QuantityAggregator.Aggregate([element]));

        Assert.Equal(QuantityAggregator.NoType, row.TypeName);
        Assert.Equal(QuantityAggregator.NoLevel, row.Level);
    }

    [Fact]
    public void Totals_by_category_sum_all_levels()
    {
        var rows = QuantityAggregator.Aggregate([Wall(area: 10), Wall(area: 5, level: "Superior")]);
        var total = Assert.Single(QuantityAggregator.TotalsByCategory(rows));

        Assert.Equal(2, total.Count);
        Assert.Equal(15, total.AreaM2);
    }

    [Fact]
    public void Csv_uses_semicolon_and_brazilian_decimal_comma()
    {
        var csv = new CsvWriter().Quantities([new QuantityRow("Paredes", "Parede 15cm", "Térreo", 2, 15.5, 2.25, 0)]);
        var lines = csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal("Categoria;Tipo;Pavimento;Quantidade;Área (m²);Volume (m³);Comprimento (m)", lines[0]);
        Assert.Equal("Paredes;Parede 15cm;Térreo;2;15,5;2,25;0", lines[1]);
    }

    [Theory]
    [InlineData("simples", "simples")]
    [InlineData("com;ponto e vírgula", "\"com;ponto e vírgula\"")]
    [InlineData("com \"aspas\"", "\"com \"\"aspas\"\"\"")]
    [InlineData("=HYPERLINK(\"x\")", "\"'=HYPERLINK(\"\"x\"\")\"")]
    [InlineData("-12,5", "-12,5")]
    [InlineData("", "")]
    public void Csv_escapes_values(string input, string expected)
    {
        Assert.Equal(expected, new CsvWriter().Escape(input));
    }

    [Fact]
    public void Csv_can_use_invariant_culture()
    {
        var csv = new CsvWriter(',', CultureInfo.InvariantCulture).Write(["a"], [[1.5]]);
        Assert.Contains("1.5", csv);
    }

    [Fact]
    public void Validation_report_exports_to_csv()
    {
        var report = new ValidationEngine(RuleSetLoader.Default()).Run([Wall(materials: 0)]);
        var csv = new CsvWriter().Validation(report);

        Assert.Contains("Erro;BF001;", csv);
        Assert.Contains("Sem material atribuído.", csv);
    }
}
