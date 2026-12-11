using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using BimFlow.Revit.Services;

namespace BimFlow.Revit.Commands;

/// <summary>Cria uma prancha com planta baixa para cada pavimento que ainda não tem.</summary>
[Transaction(TransactionMode.Manual)]
public sealed class GenerateSheetsCommand : CommandBase
{
    protected override Result Run(UIDocument uidoc, Document doc)
    {
        var plan = SheetService.Plan(doc);
        if (plan.ToCreate.Count == 0)
        {
            TaskDialog.Show(Title, "Todos os pavimentos já têm prancha. Nada a fazer.");
            return Result.Succeeded;
        }

        var preview = string.Join("\n", plan.ToCreate.Select(s => $"• {s.SheetNumber} - {s.SheetName}"));
        if (plan.Skipped.Count > 0)
            preview += "\n\nIgnorados:\n" + string.Join("\n", plan.Skipped.Select(s => $"• {s.LevelName}: {s.Reason}"));

        if (!Confirm($"Criar {plan.ToCreate.Count} prancha(s)?", preview))
            return Result.Cancelled;

        var run = SheetService.Execute(doc);
        TaskDialog.Show(Title, $"{run.Created.Count} prancha(s) criada(s).");
        return Result.Succeeded;
    }
}
