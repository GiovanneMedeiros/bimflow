using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;
using BimFlow.Core.Numbering;
using BimFlow.Revit.Infrastructure;

namespace BimFlow.Revit.Services;

internal sealed record NumberingRun(NumberingResult Result, int Applied, bool DryRun);

internal static class RoomNumberingService
{
    public static NumberingResult Plan(Document doc, NumberingOptions? options = null)
    {
        var rooms = PlacedRooms(doc);
        var items = rooms.Select(r =>
        {
            var point = ((LocationPoint)r.Location).Point;
            return new NumberingItem(r.Id.Value, r.Level?.Name ?? "(sem pavimento)", point.X.ToMeters(), point.Y.ToMeters(), r.Number);
        });

        options ??= new NumberingOptions();
        if (options.LevelOrder.Count == 0)
            options = options with { LevelOrder = ModelQueryService.Levels(doc).Select(l => l.Name).ToList() };

        return NumberingPlanner.Plan(items, options);
    }

    public static NumberingRun Execute(Document doc, NumberingOptions? options = null, bool dryRun = false)
    {
        var result = Plan(doc, options);
        var changes = result.Changes;
        if (dryRun || changes.Count == 0) return new NumberingRun(result, 0, dryRun);

        using var transaction = new Transaction(doc, "BimFlow - Numerar ambientes");
        transaction.Start();

        // Duas passadas: primeiro um número temporário, depois o definitivo.
        // Sem isso, trocar 101 ↔ 102 criaria números repetidos no meio do caminho.
        var rooms = changes.Select(c => (Change: c, Room: (Room)doc.GetElement(c.Id.ToElementId()))).ToList();
        foreach (var (change, room) in rooms) room.Number = $"~tmp{change.Id}";
        foreach (var (change, room) in rooms) room.Number = change.NewNumber;

        transaction.Commit();
        return new NumberingRun(result, rooms.Count, false);
    }

    private static List<Room> PlacedRooms(Document doc) =>
        new FilteredElementCollector(doc)
            .OfCategory(BuiltInCategory.OST_Rooms)
            .WhereElementIsNotElementType()
            .OfType<Room>()
            .Where(r => r.Area > 0 && r.Location is LocationPoint)
            .ToList();
}
