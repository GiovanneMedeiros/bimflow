using System.Globalization;
using BimFlow.Core.Models;

namespace BimFlow.Core.Sheets;

public sealed record SheetPlanOptions
{
    /// <summary>Prefixo do número da prancha (ex.: "ARQ-").</summary>
    public string NumberPrefix { get; init; } = "ARQ-";

    public int NumberDigits { get; init; } = 2;

    public int Start { get; init; } = 1;

    /// <summary>Nome da prancha. Aceita <c>{level}</c>.</summary>
    public string NameTemplate { get; init; } = "PLANTA BAIXA - {level}";

    /// <summary>Nome da vista criada para cada pavimento. Aceita <c>{level}</c>.</summary>
    public string ViewNameTemplate { get; init; } = "BF - PLANTA - {level}";

    public bool UpperCase { get; init; } = true;
}

public sealed record SheetSpec(long LevelId, string LevelName, string SheetNumber, string SheetName, string ViewName);

public sealed record SkippedLevel(long LevelId, string LevelName, string Reason);

public sealed record SheetPlan(IReadOnlyList<SheetSpec> ToCreate, IReadOnlyList<SkippedLevel> Skipped)
{
    public string Summary => ToCreate.Count == 0
        ? "Nenhuma prancha nova a criar."
        : $"{ToCreate.Count} prancha(s) a criar: {string.Join(", ", ToCreate.Select(s => s.SheetNumber))}." +
          (Skipped.Count > 0 ? $" {Skipped.Count} pavimento(s) ignorado(s)." : "");
}

/// <summary>
/// Decide quais pranchas criar, uma por pavimento, sem repetir números nem nomes
/// que já existem no projeto. O add-in só executa o plano.
/// </summary>
public static class SheetPlanner
{
    public static SheetPlan Plan(
        IEnumerable<LevelInfo> levels,
        IEnumerable<string> existingSheetNumbers,
        IEnumerable<string> existingSheetNames,
        SheetPlanOptions? options = null)
    {
        options ??= new SheetPlanOptions();
        if (options.NumberDigits is < 1 or > 6) throw new ArgumentOutOfRangeException(nameof(options), "NumberDigits deve ficar entre 1 e 6.");

        var usedNumbers = new HashSet<string>(existingSheetNumbers, StringComparer.OrdinalIgnoreCase);
        var usedNames = new HashSet<string>(existingSheetNames, StringComparer.OrdinalIgnoreCase);

        var toCreate = new List<SheetSpec>();
        var skipped = new List<SkippedLevel>();
        var next = options.Start;

        foreach (var level in levels.OrderBy(l => l.ElevationM).ThenBy(l => l.Name, StringComparer.Ordinal))
        {
            var levelName = options.UpperCase ? level.Name.ToUpper(CultureInfo.GetCultureInfo("pt-BR")) : level.Name;
            var sheetName = options.NameTemplate.Replace("{level}", levelName, StringComparison.OrdinalIgnoreCase);

            if (!usedNames.Add(sheetName))
            {
                skipped.Add(new SkippedLevel(level.Id, level.Name, $"Já existe uma prancha chamada \"{sheetName}\"."));
                continue;
            }

            string number;
            do
            {
                number = options.NumberPrefix + next++.ToString(new string('0', options.NumberDigits), CultureInfo.InvariantCulture);
            }
            while (!usedNumbers.Add(number));

            var viewName = options.ViewNameTemplate.Replace("{level}", levelName, StringComparison.OrdinalIgnoreCase);
            toCreate.Add(new SheetSpec(level.Id, level.Name, number, sheetName, viewName));
        }

        return new SheetPlan(toCreate, skipped);
    }
}
