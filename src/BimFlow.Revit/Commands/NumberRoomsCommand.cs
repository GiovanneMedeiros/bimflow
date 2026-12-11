using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using BimFlow.Revit.Services;

namespace BimFlow.Revit.Commands;

/// <summary>Numera os ambientes por pavimento, na ordem de leitura da planta (101, 102...).</summary>
[Transaction(TransactionMode.Manual)]
public sealed class NumberRoomsCommand : CommandBase
{
    protected override Result Run(UIDocument uidoc, Document doc)
    {
        var plan = RoomNumberingService.Plan(doc);
        var changes = plan.Changes;

        if (plan.Assignments.Count == 0)
        {
            TaskDialog.Show(Title, "Nenhum ambiente colocado no modelo.");
            return Result.Succeeded;
        }
        if (changes.Count == 0)
        {
            TaskDialog.Show(Title, "Os ambientes já estão numerados corretamente.");
            return Result.Succeeded;
        }

        var preview = string.Join("\n", changes.Take(15).Select(c => $"• {c.Level}: {c.OldNumber ?? "(vazio)"} → {c.NewNumber}"));
        if (changes.Count > 15) preview += $"\n… e mais {changes.Count - 15}.";

        if (!Confirm($"Renumerar {changes.Count} ambiente(s)?", preview))
            return Result.Cancelled;

        var run = RoomNumberingService.Execute(doc);
        TaskDialog.Show(Title, $"{run.Applied} ambiente(s) renumerado(s).");
        return Result.Succeeded;
    }
}
