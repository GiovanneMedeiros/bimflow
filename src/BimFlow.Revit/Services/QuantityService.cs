using Autodesk.Revit.DB;
using BimFlow.Core.Export;
using BimFlow.Core.Quantities;
using BimFlow.Revit.Infrastructure;

namespace BimFlow.Revit.Services;

internal sealed record QuantityRun(IReadOnlyList<QuantityRow> Rows, string? CsvPath);

internal static class QuantityService
{
    /// <summary>Categorias que entram no quantitativo (ambientes ficam de fora: área de ambiente não é serviço).</summary>
    private static readonly BuiltInCategory[] Categories =
    [
        BuiltInCategory.OST_Walls,
        BuiltInCategory.OST_Floors,
        BuiltInCategory.OST_Roofs,
        BuiltInCategory.OST_Ceilings,
        BuiltInCategory.OST_Doors,
        BuiltInCategory.OST_Windows,
        BuiltInCategory.OST_StructuralColumns,
        BuiltInCategory.OST_StructuralFraming,
        BuiltInCategory.OST_StructuralFoundation,
    ];

    public static QuantityRun Run(Document doc, BuiltInCategory? only = null, bool writeCsv = true)
    {
        var categories = only is { } c ? new[] { c } : Categories;
        var rows = QuantityAggregator.Aggregate(ElementExtractor.Extract(doc, categories));

        string? csvPath = null;
        if (writeCsv && rows.Count > 0)
        {
            csvPath = OutputPaths.NewReportPath(doc, "quantitativos");
            File.WriteAllText(csvPath, new CsvWriter().Quantities(rows), CsvWriter.FileEncoding);
        }

        return new QuantityRun(rows, csvPath);
    }
}
