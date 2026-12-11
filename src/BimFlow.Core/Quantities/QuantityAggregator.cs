using BimFlow.Core.Models;

namespace BimFlow.Core.Quantities;

public sealed record QuantityRow(
    string Category,
    string TypeName,
    string Level,
    int Count,
    double AreaM2,
    double VolumeM3,
    double LengthM);

/// <summary>Agrupa elementos em linhas de quantitativo (categoria → tipo → pavimento).</summary>
public static class QuantityAggregator
{
    public const string NoLevel = "(sem pavimento)";
    public const string NoType = "(sem tipo)";

    public static IReadOnlyList<QuantityRow> Aggregate(IEnumerable<ElementInfo> elements, bool groupByLevel = true, int decimals = 2)
    {
        return elements
            .GroupBy(e => (
                Category: e.CategoryLabel,
                Type: string.IsNullOrWhiteSpace(e.TypeName) ? NoType : e.TypeName!,
                Level: groupByLevel ? (string.IsNullOrWhiteSpace(e.Level) ? NoLevel : e.Level!) : "Todos"))
            .Select(g => new QuantityRow(
                g.Key.Category,
                g.Key.Type,
                g.Key.Level,
                g.Count(),
                Math.Round(g.Sum(e => e.AreaM2 ?? 0), decimals),
                Math.Round(g.Sum(e => e.VolumeM3 ?? 0), decimals),
                Math.Round(g.Sum(e => e.LengthM ?? 0), decimals)))
            .OrderBy(r => r.Category, StringComparer.CurrentCulture)
            .ThenBy(r => r.TypeName, StringComparer.CurrentCulture)
            .ThenBy(r => r.Level, StringComparer.CurrentCulture)
            .ToList();
    }

    /// <summary>Totais por categoria — o resumo que o agente de IA devolve ao usuário.</summary>
    public static IReadOnlyList<QuantityRow> TotalsByCategory(IEnumerable<QuantityRow> rows, int decimals = 2) =>
        rows.GroupBy(r => r.Category)
            .Select(g => new QuantityRow(g.Key, "Total", "Todos",
                g.Sum(r => r.Count),
                Math.Round(g.Sum(r => r.AreaM2), decimals),
                Math.Round(g.Sum(r => r.VolumeM3), decimals),
                Math.Round(g.Sum(r => r.LengthM), decimals)))
            .OrderBy(r => r.Category, StringComparer.CurrentCulture)
            .ToList();
}
