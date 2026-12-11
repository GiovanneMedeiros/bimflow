namespace BimFlow.Core.Validation;

public enum Severity
{
    Info = 0,
    Warning = 1,
    Error = 2,
}

/// <summary>Um problema encontrado em um elemento.</summary>
public sealed record ValidationIssue(
    long ElementId,
    string Category,
    string ElementName,
    string RuleCode,
    string Message,
    Severity Severity);

/// <summary>Resultado de uma verificação completa do modelo.</summary>
public sealed class ValidationReport
{
    public ValidationReport(IReadOnlyList<ValidationIssue> issues, int elementsChecked, IReadOnlyList<string> rulesApplied)
    {
        Issues = issues;
        ElementsChecked = elementsChecked;
        RulesApplied = rulesApplied;
    }

    public IReadOnlyList<ValidationIssue> Issues { get; }
    public int ElementsChecked { get; }
    public IReadOnlyList<string> RulesApplied { get; }

    public bool IsClean => Issues.Count == 0;
    public int ErrorCount => Issues.Count(i => i.Severity == Severity.Error);
    public int WarningCount => Issues.Count(i => i.Severity == Severity.Warning);

    /// <summary>Ids únicos dos elementos com problema (útil para selecionar no Revit).</summary>
    public IReadOnlyList<long> AffectedElementIds => Issues.Select(i => i.ElementId).Distinct().ToList();

    public IReadOnlyDictionary<string, int> CountByRule =>
        Issues.GroupBy(i => i.RuleCode)
              .OrderBy(g => g.Key, StringComparer.Ordinal)
              .ToDictionary(g => g.Key, g => g.Count());

    public string Summary =>
        IsClean
            ? $"Nenhum problema encontrado em {ElementsChecked} elementos."
            : $"{Issues.Count} problema(s) em {AffectedElementIds.Count} elemento(s): " +
              $"{ErrorCount} erro(s), {WarningCount} aviso(s). {ElementsChecked} elementos verificados.";
}
