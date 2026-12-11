using Autodesk.Revit.DB;
using BimFlow.Core.Export;
using BimFlow.Core.Validation;
using BimFlow.Revit.Infrastructure;

namespace BimFlow.Revit.Services;

internal sealed record ValidationRun(ValidationReport Report, string? CsvPath, string RulesSource);

internal static class ValidationService
{
    public static ValidationRun Run(Document doc, bool writeCsv = true)
    {
        var (rules, source) = LoadRules();
        var report = new ValidationEngine(rules).Run(ElementExtractor.Extract(doc));

        string? csvPath = null;
        if (writeCsv && !report.IsClean)
        {
            csvPath = OutputPaths.NewReportPath(doc, "verificacao");
            File.WriteAllText(csvPath, new CsvWriter().Validation(report), CsvWriter.FileEncoding);
        }

        return new ValidationRun(report, csvPath, source);
    }

    /// <summary>Usa o rules.json ao lado do add-in; se não existir, as regras padrão.</summary>
    private static (IReadOnlyList<IValidationRule> Rules, string Source) LoadRules()
    {
        var path = OutputPaths.RulesFile;
        return File.Exists(path)
            ? (RuleSetLoader.FromFile(path), path)
            : (RuleSetLoader.Default(), "regras padrão");
    }
}
