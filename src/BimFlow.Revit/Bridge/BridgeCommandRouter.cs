using Autodesk.Revit.UI;
using BimFlow.Core.Bridge;
using BimFlow.Core.Models;
using BimFlow.Core.Numbering;
using BimFlow.Core.Quantities;
using BimFlow.Core.Sheets;
using BimFlow.Revit.Infrastructure;
using BimFlow.Revit.Services;

namespace BimFlow.Revit.Bridge;

/// <summary>
/// Traduz cada comando da ponte em uma chamada aos mesmos serviços usados pelos botões.
/// Roda na thread do Revit. Comandos que alteram o modelo são simulação por padrão (dry_run = true):
/// o agente precisa pedir explicitamente para aplicar.
/// </summary>
internal static class BridgeCommandRouter
{
    private const int MaxListItems = 50;

    public static BridgeResponse Handle(UIApplication app, BridgeRequest request)
    {
        var uidoc = app.ActiveUIDocument;
        if (uidoc?.Document is not { IsFamilyDocument: false } doc)
            return BridgeResponse.Failure(request.Id, "Nenhum projeto aberto no Revit.");

        var args = request.Args;
        object? result = request.Command switch
        {
            BridgeCommands.ModelSummary => ModelQueryService.Summary(doc),

            BridgeCommands.ListLevels => ModelQueryService.Levels(doc),

            BridgeCommands.CountElements => ModelQueryService.CountElements(
                doc,
                ResolveCategory(BridgeProtocol.GetString(args, "category")),
                BridgeProtocol.GetString(args, "level")),

            BridgeCommands.ValidateModel => Validate(doc),

            BridgeCommands.GetQuantities => Quantities(doc, BridgeProtocol.GetString(args, "category")),

            BridgeCommands.CreateSheets => CreateSheets(doc,
                BridgeProtocol.GetBool(args, "dry_run", defaultValue: true),
                BridgeProtocol.GetString(args, "prefix")),

            BridgeCommands.NumberRooms => NumberRooms(doc,
                BridgeProtocol.GetBool(args, "dry_run", defaultValue: true),
                BridgeProtocol.GetString(args, "format")),

            BridgeCommands.SelectElements => Select(uidoc, BridgeProtocol.GetLongArray(args, "ids")),

            _ => throw new BridgeProtocolException($"Comando desconhecido: {request.Command}"),
        };

        return BridgeResponse.Success(request.Id, result);
    }

    private static string ResolveCategory(string? input) =>
        CategoryAliases.TryResolve(input, out var key)
            ? key
            : throw new BridgeProtocolException(
                $"Categoria \"{input}\" não reconhecida. Exemplos: paredes, portas, janelas, pilares, vigas, ambientes.");

    private static object Validate(Autodesk.Revit.DB.Document doc)
    {
        var run = ValidationService.Run(doc);
        var report = run.Report;
        return new
        {
            summary = report.Summary,
            errors = report.ErrorCount,
            warnings = report.WarningCount,
            byRule = report.CountByRule,
            issues = report.Issues.Take(MaxListItems).Select(i => new { i.ElementId, i.Category, i.RuleCode, i.Message, i.Severity }),
            truncated = report.Issues.Count > MaxListItems,
            reportFile = run.CsvPath,
        };
    }

    private static object Quantities(Autodesk.Revit.DB.Document doc, string? category)
    {
        Autodesk.Revit.DB.BuiltInCategory? only = null;
        if (!string.IsNullOrWhiteSpace(category))
        {
            var key = ResolveCategory(category);
            only = RevitExtensions.TryParseCategory(key, out var bic) ? bic : throw new BridgeProtocolException($"Categoria inválida: {key}");
        }

        var run = QuantityService.Run(doc, only);
        return new
        {
            totals = QuantityAggregator.TotalsByCategory(run.Rows),
            rows = run.Rows.Take(MaxListItems),
            truncated = run.Rows.Count > MaxListItems,
            reportFile = run.CsvPath,
            units = new { area = "m²", volume = "m³", length = "m" },
        };
    }

    private static object CreateSheets(Autodesk.Revit.DB.Document doc, bool dryRun, string? prefix)
    {
        var options = string.IsNullOrWhiteSpace(prefix) ? new SheetPlanOptions() : new SheetPlanOptions { NumberPrefix = prefix };
        var run = SheetService.Execute(doc, options, dryRun);
        return new
        {
            dryRun = run.DryRun,
            summary = run.Plan.Summary,
            planned = run.Plan.ToCreate.Select(s => new { s.SheetNumber, s.SheetName, s.LevelName }),
            skipped = run.Plan.Skipped,
            created = run.Created,
            note = run.DryRun ? "Simulação: nada foi alterado. Chame de novo com dry_run=false para criar." : null,
        };
    }

    private static object NumberRooms(Autodesk.Revit.DB.Document doc, bool dryRun, string? format)
    {
        var options = string.IsNullOrWhiteSpace(format) ? new NumberingOptions() : new NumberingOptions { Format = format };
        var run = RoomNumberingService.Execute(doc, options, dryRun);
        var changes = run.Result.Changes;
        return new
        {
            dryRun = run.DryRun,
            totalRooms = run.Result.Assignments.Count,
            toChange = changes.Count,
            applied = run.Applied,
            changes = changes.Take(MaxListItems).Select(c => new { c.Id, c.Level, from = c.OldNumber, to = c.NewNumber }),
            note = run.DryRun ? "Simulação: nada foi alterado. Chame de novo com dry_run=false para aplicar." : null,
        };
    }

    private static object Select(UIDocument uidoc, IReadOnlyList<long> ids)
    {
        if (ids.Count == 0) throw new BridgeProtocolException("Informe ao menos um id em \"ids\".");

        var elementIds = ids.Select(id => id.ToElementId()).Where(id => uidoc.Document.GetElement(id) is not null).ToList();
        uidoc.Selection.SetElementIds(elementIds);
        if (elementIds.Count > 0) uidoc.ShowElements(elementIds);

        return new { selected = elementIds.Count, notFound = ids.Count - elementIds.Count };
    }
}
