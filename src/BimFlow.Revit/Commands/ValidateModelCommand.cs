using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using BimFlow.Core.Export;
using BimFlow.Revit.Infrastructure;
using BimFlow.Revit.Services;

namespace BimFlow.Revit.Commands;

/// <summary>Verifica o modelo contra as regras do rules.json e seleciona os elementos com problema.</summary>
[Transaction(TransactionMode.ReadOnly)]
public sealed class ValidateModelCommand : CommandBase
{
    protected override Result Run(UIDocument uidoc, Document doc)
    {
        var run = ValidationService.Run(doc);
        var report = run.Report;

        if (report.IsClean)
        {
            TaskDialog.Show(Title, $"Modelo dentro do padrão. {report.Summary}");
            return Result.Succeeded;
        }

        uidoc.Selection.SetElementIds(report.AffectedElementIds.Select(id => id.ToElementId()).ToList());

        var byRule = string.Join("\n", report.CountByRule.Select(kv => $"• {kv.Key}: {kv.Value}"));
        var examples = string.Join("\n", report.Issues.Take(8).Select(i =>
            $"[{CsvWriter.SeverityLabel(i.Severity)}] {i.Category} {i.ElementId}: {i.Message}"));

        var dialog = new TaskDialog(Title)
        {
            MainInstruction = report.Summary,
            MainContent = $"Por regra:\n{byRule}\n\nExemplos:\n{examples}\n\nOs elementos com problema foram selecionados.",
            ExpandedContent = $"Regras usadas: {run.RulesSource}",
        };
        if (run.CsvPath is not null) dialog.FooterText = $"Relatório completo: {run.CsvPath}";
        dialog.Show();

        return Result.Succeeded;
    }
}
