using System.Globalization;
using System.Text.RegularExpressions;

namespace BimFlow.Core.Numbering;

/// <summary>Elemento a numerar (ambiente, porta, janela...). Coordenadas em metros, vistas em planta.</summary>
public sealed record NumberingItem(long Id, string Level, double X, double Y, string? CurrentNumber = null);

public sealed record NumberAssignment(long Id, string Level, string? OldNumber, string NewNumber)
{
    public bool Changed => !string.Equals(OldNumber, NewNumber, StringComparison.Ordinal);
}

public sealed record NumberingResult(IReadOnlyList<NumberAssignment> Assignments)
{
    public IReadOnlyList<NumberAssignment> Changes => Assignments.Where(a => a.Changed).ToList();
}

/// <summary>
/// Opções de numeração.
/// <para>Formato aceita os marcadores <c>{level}</c> e <c>{seq}</c>, com casas opcionais: <c>{seq:00}</c>.</para>
/// <para>Exemplo: "{level}{seq:00}" → 101, 102... no pavimento 1.</para>
/// </summary>
public sealed record NumberingOptions
{
    public string Format { get; init; } = "{level}{seq:00}";

    /// <summary>Ordem dos pavimentos (de baixo para cima). Se vazio, usa a ordem alfabética.</summary>
    public IReadOnlyList<string> LevelOrder { get; init; } = [];

    /// <summary>Código de cada pavimento no número. Se ausente, usa a posição (1, 2, 3...).</summary>
    public IReadOnlyDictionary<string, string> LevelCodes { get; init; } = new Dictionary<string, string>();

    /// <summary>Distância (m) em Y para considerar dois itens na mesma "linha" da planta.</summary>
    public double RowTolerance { get; init; } = 1.0;

    public int Start { get; init; } = 1;
}

/// <summary>
/// Calcula a numeração em ordem de leitura da planta: por pavimento, depois de cima para baixo
/// e da esquerda para a direita. Só calcula — quem grava no Revit é o add-in. Isso permite
/// mostrar uma prévia (e testar tudo sem o Revit).
/// </summary>
public static class NumberingPlanner
{
    private static readonly Regex Token = new(@"\{(level|seq)(?::(0+))?\}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static NumberingResult Plan(IEnumerable<NumberingItem> items, NumberingOptions? options = null)
    {
        options ??= new NumberingOptions();
        ValidateFormat(options.Format);
        if (options.RowTolerance < 0) throw new ArgumentOutOfRangeException(nameof(options), "RowTolerance não pode ser negativo.");

        var list = items.ToList();
        var levels = OrderLevels(list.Select(i => i.Level).Distinct(), options.LevelOrder);

        var assignments = new List<NumberAssignment>(list.Count);
        for (var levelIndex = 0; levelIndex < levels.Count; levelIndex++)
        {
            var level = levels[levelIndex];
            var code = options.LevelCodes.TryGetValue(level, out var c) ? c : (levelIndex + 1).ToString(CultureInfo.InvariantCulture);

            var ordered = ReadingOrder(list.Where(i => i.Level == level), options.RowTolerance);
            var seq = options.Start;
            foreach (var item in ordered)
                assignments.Add(new NumberAssignment(item.Id, level, item.CurrentNumber, Render(options.Format, code, seq++)));
        }

        var duplicated = assignments.GroupBy(a => a.NewNumber).FirstOrDefault(g => g.Count() > 1);
        if (duplicated is not null)
            throw new InvalidOperationException(
                $"O formato \"{options.Format}\" gera números repetidos (\"{duplicated.Key}\"). Inclua {{level}} ou use códigos de pavimento distintos.");

        return new NumberingResult(assignments);
    }

    public static string Render(string format, string levelCode, int seq) =>
        Token.Replace(format, m =>
        {
            if (m.Groups[1].Value.Equals("level", StringComparison.OrdinalIgnoreCase)) return levelCode;
            var pad = m.Groups[2].Success ? m.Groups[2].Value.Length : 0;
            return seq.ToString(new string('0', Math.Max(pad, 1)), CultureInfo.InvariantCulture);
        });

    private static void ValidateFormat(string format)
    {
        if (string.IsNullOrWhiteSpace(format) || !Regex.IsMatch(format, @"\{seq(?::0+)?\}", RegexOptions.IgnoreCase))
            throw new ArgumentException("O formato precisa conter {seq}.", nameof(format));
    }

    private static List<string> OrderLevels(IEnumerable<string> present, IReadOnlyList<string> order)
    {
        var presentSet = present.ToHashSet();
        var ordered = order.Where(presentSet.Contains).ToList();
        ordered.AddRange(presentSet.Except(ordered).OrderBy(l => l, StringComparer.CurrentCulture));
        return ordered;
    }

    /// <summary>
    /// Agrupa em linhas (Y parecido) de cima para baixo e ordena cada linha da esquerda para a direita.
    /// Cada linha é ancorada no primeiro item, para não "escorregar" em plantas inclinadas.
    /// </summary>
    private static IEnumerable<NumberingItem> ReadingOrder(IEnumerable<NumberingItem> items, double tolerance)
    {
        var rows = new List<List<NumberingItem>>();
        foreach (var item in items.OrderByDescending(i => i.Y).ThenBy(i => i.X))
        {
            var row = rows.LastOrDefault();
            if (row is not null && row[0].Y - item.Y <= tolerance) row.Add(item);
            else rows.Add([item]);
        }

        return rows.SelectMany(r => r.OrderBy(i => i.X).ThenBy(i => i.Id));
    }
}
