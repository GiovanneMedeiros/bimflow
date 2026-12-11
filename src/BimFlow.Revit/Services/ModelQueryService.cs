using Autodesk.Revit.DB;
using BimFlow.Core.Models;
using BimFlow.Revit.Infrastructure;

namespace BimFlow.Revit.Services;

/// <summary>Consultas somente leitura, usadas principalmente pelo agente de IA.</summary>
internal static class ModelQueryService
{
    public static IReadOnlyList<LevelInfo> Levels(Document doc) =>
        new FilteredElementCollector(doc)
            .OfClass(typeof(Level))
            .Cast<Level>()
            .OrderBy(l => l.Elevation)
            .Select(l => new LevelInfo(l.Id.Value, l.Name, Math.Round(l.Elevation.ToMeters(), 3)))
            .ToList();

    public static object Summary(Document doc)
    {
        var counts = ElementExtractor.Collect(doc)
            .GroupBy(e => e.Category!.Name)
            .OrderByDescending(g => g.Count())
            .ToDictionary(g => g.Key, g => g.Count());

        var sheets = new FilteredElementCollector(doc).OfClass(typeof(ViewSheet)).Cast<ViewSheet>().Count(s => !s.IsPlaceholder);

        return new
        {
            title = doc.Title,
            path = doc.PathName,
            isWorkshared = doc.IsWorkshared,
            levels = Levels(doc).Select(l => new { l.Name, l.ElevationM }),
            sheets,
            elementCounts = counts,
        };
    }

    public static object CountElements(Document doc, string categoryKey, string? level)
    {
        if (!RevitExtensions.TryParseCategory(categoryKey, out var category))
            throw new ArgumentException($"Categoria desconhecida: {categoryKey}");

        var elements = ElementExtractor.Collect(doc, [category])
            .Select(e => new { Element = e, Level = e.LevelName(doc) ?? "(sem pavimento)" })
            .ToList();

        if (!string.IsNullOrWhiteSpace(level))
        {
            var normalized = CategoryAliases.Normalize(level);
            elements = elements.Where(x => CategoryAliases.Normalize(x.Level).Contains(normalized)).ToList();
        }

        return new
        {
            category = categoryKey,
            level,
            total = elements.Count,
            byLevel = elements.GroupBy(x => x.Level).ToDictionary(g => g.Key, g => g.Count()),
            byType = elements.GroupBy(x => x.Element.TypeName(doc) ?? "(sem tipo)")
                             .OrderByDescending(g => g.Count())
                             .Take(20)
                             .ToDictionary(g => g.Key, g => g.Count()),
        };
    }
}
