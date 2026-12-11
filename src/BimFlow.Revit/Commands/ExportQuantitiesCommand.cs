using System.Diagnostics;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using BimFlow.Core.Quantities;
using BimFlow.Revit.Services;

namespace BimFlow.Revit.Commands;

/// <summary>Exporta quantitativos (m², m³, m e contagem) para um CSV que abre no Excel.</summary>
[Transaction(TransactionMode.ReadOnly)]
public sealed class ExportQuantitiesCommand : CommandBase
{
    protected override Result Run(UIDocument uidoc, Document doc)
    {
        var run = QuantityService.Run(doc);
        if (run.CsvPath is null)
        {
            TaskDialog.Show(Title, "Nenhum elemento quantificável encontrado.");
            return Result.Succeeded;
        }

        var totals = QuantityAggregator.TotalsByCategory(run.Rows);
        var summary = string.Join("\n", totals.Select(t => $"• {t.Category}: {t.Count} un. | {t.AreaM2:0.##} m² | {t.VolumeM3:0.##} m³"));

        var dialog = new TaskDialog(Title)
        {
            MainInstruction = "Quantitativos exportados",
            MainContent = summary,
            FooterText = run.CsvPath,
        };
        dialog.AddCommandLink(TaskDialogCommandLinkId.CommandLink1, "Abrir no Excel");
        dialog.AddCommandLink(TaskDialogCommandLinkId.CommandLink2, "Fechar");

        if (dialog.Show() == TaskDialogResult.CommandLink1)
            Process.Start(new ProcessStartInfo(run.CsvPath) { UseShellExecute = true });

        return Result.Succeeded;
    }
}
