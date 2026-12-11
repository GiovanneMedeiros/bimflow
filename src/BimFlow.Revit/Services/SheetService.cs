using Autodesk.Revit.DB;
using BimFlow.Core.Sheets;
using BimFlow.Revit.Infrastructure;

namespace BimFlow.Revit.Services;

internal sealed record SheetRun(SheetPlan Plan, IReadOnlyList<string> Created, bool DryRun);

internal static class SheetService
{
    /// <summary>Calcula o plano. Não altera o modelo.</summary>
    public static SheetPlan Plan(Document doc, SheetPlanOptions? options = null)
    {
        var sheets = new FilteredElementCollector(doc)
            .OfClass(typeof(ViewSheet))
            .Cast<ViewSheet>()
            .Where(s => !s.IsPlaceholder)
            .ToList();

        return SheetPlanner.Plan(
            ModelQueryService.Levels(doc),
            sheets.Select(s => s.SheetNumber),
            sheets.Select(s => s.Name),
            options);
    }

    /// <summary>
    /// Cria, para cada pavimento do plano, uma vista de planta e uma prancha com a vista centralizada.
    /// Tudo em uma única transação: se algo falhar, nada fica pela metade.
    /// </summary>
    public static SheetRun Execute(Document doc, SheetPlanOptions? options = null, bool dryRun = false)
    {
        var plan = Plan(doc, options);
        if (dryRun || plan.ToCreate.Count == 0) return new SheetRun(plan, [], dryRun);

        var titleBlockId = new FilteredElementCollector(doc)
            .OfCategory(BuiltInCategory.OST_TitleBlocks)
            .WhereElementIsElementType()
            .FirstElementId();
        if (titleBlockId == ElementId.InvalidElementId)
            throw new InvalidOperationException("O projeto não tem nenhuma família de carimbo (folha). Carregue uma e tente de novo.");

        var floorPlanType = new FilteredElementCollector(doc)
            .OfClass(typeof(ViewFamilyType))
            .Cast<ViewFamilyType>()
            .FirstOrDefault(t => t.ViewFamily == ViewFamily.FloorPlan)
            ?? throw new InvalidOperationException("Nenhum tipo de vista de planta encontrado no projeto.");

        var viewNames = new HashSet<string>(
            new FilteredElementCollector(doc).OfClass(typeof(View)).Cast<View>().Select(v => v.Name),
            StringComparer.OrdinalIgnoreCase);

        var created = new List<string>();
        using var transaction = new Transaction(doc, "BimFlow - Gerar pranchas");
        transaction.Start();

        foreach (var spec in plan.ToCreate)
        {
            if (doc.GetElement(spec.LevelId.ToElementId()) is not Level level) continue;

            var view = ViewPlan.Create(doc, floorPlanType.Id, level.Id);
            view.Name = UniqueName(spec.ViewName, viewNames);

            var sheet = ViewSheet.Create(doc, titleBlockId);
            sheet.SheetNumber = spec.SheetNumber;
            sheet.Name = spec.SheetName;

            if (Viewport.CanAddViewToSheet(doc, sheet.Id, view.Id))
            {
                var outline = sheet.Outline;
                var center = new XYZ((outline.Min.U + outline.Max.U) / 2, (outline.Min.V + outline.Max.V) / 2, 0);
                Viewport.Create(doc, sheet.Id, view.Id, center);
            }

            created.Add($"{spec.SheetNumber} - {spec.SheetName}");
        }

        transaction.Commit();
        return new SheetRun(plan, created, false);
    }

    private static string UniqueName(string desired, HashSet<string> used)
    {
        var name = desired;
        for (var i = 2; !used.Add(name); i++) name = $"{desired} ({i})";
        return name;
    }
}
