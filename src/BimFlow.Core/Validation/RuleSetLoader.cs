using System.Text.Json;
using System.Text.Json.Serialization;

namespace BimFlow.Core.Validation;

/// <summary>
/// Carrega regras de um arquivo JSON. Assim cada escritório ajusta o padrão
/// sem precisar recompilar o plugin.
/// </summary>
public static class RuleSetLoader
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static IReadOnlyList<IValidationRule> FromJson(string json)
    {
        RuleSetDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<RuleSetDto>(json, Options);
        }
        catch (JsonException ex)
        {
            throw new RuleConfigurationException($"Arquivo de regras inválido: {ex.Message}", ex);
        }

        if (dto?.Rules is null || dto.Rules.Count == 0)
            throw new RuleConfigurationException("O arquivo de regras não contém nenhuma regra.");

        return dto.Rules.Select((r, index) => Build(r, index)).ToList();
    }

    public static IReadOnlyList<IValidationRule> FromFile(string path) => FromJson(File.ReadAllText(path));

    /// <summary>Regras padrão, usadas quando não existe arquivo de configuração.</summary>
    public static IReadOnlyList<IValidationRule> Default() => FromJson(DefaultJson);

    public const string DefaultJson = """
    {
      "rules": [
        { "type": "materialRequired", "code": "BF001", "categories": ["OST_Walls", "OST_Floors", "OST_Roofs"], "severity": "Error" },
        { "type": "requiredParameter", "code": "BF002", "parameters": ["Mark", "Marca"], "categories": ["OST_Doors", "OST_Windows"], "severity": "Warning" },
        { "type": "uniqueParameter", "code": "BF003", "parameters": ["Mark", "Marca"], "categories": ["OST_Doors", "OST_Windows"], "severity": "Error" },
        { "type": "namingPattern", "code": "BF004", "pattern": "\\d{2,3}\\s*[xX]\\s*\\d{2,3}", "target": "TypeName", "categories": ["OST_Doors", "OST_Windows"], "severity": "Warning", "hint": "O tipo deve conter as dimensões, ex.: P1 - 80x210." },
        { "type": "requiredParameter", "code": "BF005", "parameters": ["Name", "Nome"], "categories": ["OST_Rooms"], "severity": "Error" }
      ]
    }
    """;

    private static IValidationRule Build(RuleDto r, int index)
    {
        var where = $"regra #{index + 1}{(r.Code is null ? "" : $" ({r.Code})")}";
        if (string.IsNullOrWhiteSpace(r.Code)) throw new RuleConfigurationException($"{where}: \"code\" é obrigatório.");
        var severity = r.Severity ?? Severity.Warning;

        try
        {
            return r.Type?.ToLowerInvariant() switch
            {
                "materialrequired" => new MaterialRequiredRule(r.Code, r.Categories, r.Severity ?? Severity.Error),
                "requiredparameter" => new RequiredParameterRule(r.Code, Require(r.Parameters, where, "parameters"), r.Categories, severity),
                "uniqueparameter" => new UniqueParameterRule(r.Code, Require(r.Parameters, where, "parameters"), r.Categories, r.Severity ?? Severity.Error),
                "namingpattern" => new NamingPatternRule(
                    r.Code,
                    string.IsNullOrWhiteSpace(r.Pattern) ? throw new RuleConfigurationException($"{where}: \"pattern\" é obrigatório.") : r.Pattern,
                    r.Target ?? NamingTarget.Name, r.Categories, severity, r.Hint),
                _ => throw new RuleConfigurationException($"{where}: tipo \"{r.Type}\" desconhecido."),
            };
        }
        catch (ArgumentException ex)
        {
            throw new RuleConfigurationException($"{where}: {ex.Message}", ex);
        }
    }

    private static List<string> Require(List<string>? values, string where, string field) =>
        values is { Count: > 0 } ? values : throw new RuleConfigurationException($"{where}: \"{field}\" é obrigatório.");

    private sealed class RuleSetDto
    {
        public List<RuleDto>? Rules { get; set; }
    }

    private sealed class RuleDto
    {
        public string? Type { get; set; }
        public string? Code { get; set; }
        public List<string>? Categories { get; set; }
        public List<string>? Parameters { get; set; }
        public string? Pattern { get; set; }
        public NamingTarget? Target { get; set; }
        public Severity? Severity { get; set; }
        public string? Hint { get; set; }
    }
}

public sealed class RuleConfigurationException : Exception
{
    public RuleConfigurationException(string message) : base(message) { }
    public RuleConfigurationException(string message, Exception inner) : base(message, inner) { }
}
