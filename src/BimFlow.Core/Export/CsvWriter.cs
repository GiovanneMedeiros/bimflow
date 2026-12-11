using System.Globalization;
using System.Text;
using BimFlow.Core.Quantities;
using BimFlow.Core.Validation;

namespace BimFlow.Core.Export;

/// <summary>
/// Gera CSV que abre direto no Excel brasileiro: separador ";" e vírgula decimal,
/// com BOM UTF-8 para os acentos aparecerem certos.
/// </summary>
public sealed class CsvWriter
{
    public CsvWriter(char delimiter = ';', CultureInfo? culture = null)
    {
        if (delimiter is '"' or '\r' or '\n') throw new ArgumentException("Delimitador inválido.", nameof(delimiter));
        Delimiter = delimiter;
        Culture = culture ?? CultureInfo.GetCultureInfo("pt-BR");
    }

    public char Delimiter { get; }
    public CultureInfo Culture { get; }

    /// <summary>Codificação recomendada para gravar o arquivo (UTF-8 com BOM).</summary>
    public static Encoding FileEncoding { get; } = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);

    public string Write(IEnumerable<string> header, IEnumerable<IEnumerable<object?>> rows)
    {
        var sb = new StringBuilder();
        AppendRow(sb, header.Select(Escape));
        foreach (var row in rows)
            AppendRow(sb, row.Select(Format));
        return sb.ToString();
    }

    public string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;

        // Evita "CSV injection": o Excel executa células que começam com = + - @.
        if (value[0] is '=' or '+' or '-' or '@' && !double.TryParse(value, NumberStyles.Any, Culture, out _))
            value = "'" + value;

        var mustQuote = value.IndexOfAny([Delimiter, '"', '\n', '\r']) >= 0 || value != value.Trim();
        return mustQuote ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
    }

    public string Quantities(IEnumerable<QuantityRow> rows) =>
        Write(
            ["Categoria", "Tipo", "Pavimento", "Quantidade", "Área (m²)", "Volume (m³)", "Comprimento (m)"],
            rows.Select(r => new object?[] { r.Category, r.TypeName, r.Level, r.Count, r.AreaM2, r.VolumeM3, r.LengthM }));

    public string Validation(ValidationReport report) =>
        Write(
            ["Severidade", "Regra", "Id do elemento", "Categoria", "Elemento", "Problema"],
            report.Issues.Select(i => new object?[] { SeverityLabel(i.Severity), i.RuleCode, i.ElementId, i.Category, i.ElementName, i.Message }));

    public static string SeverityLabel(Severity severity) => severity switch
    {
        Severity.Error => "Erro",
        Severity.Warning => "Aviso",
        _ => "Info",
    };

    private string Format(object? value) => value switch
    {
        null => string.Empty,
        double d => d.ToString("0.##", Culture),
        float f => f.ToString("0.##", Culture),
        decimal m => m.ToString("0.##", Culture),
        IFormattable fmt => fmt.ToString(null, Culture),
        _ => Escape(value.ToString()),
    };

    /// <summary>Grava uma linha com células já formatadas/escapadas.</summary>
    private void AppendRow(StringBuilder sb, IEnumerable<string> cells)
    {
        sb.Append(string.Join(Delimiter, cells));
        sb.Append("\r\n");
    }
}
