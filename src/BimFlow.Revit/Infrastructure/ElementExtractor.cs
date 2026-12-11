using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;
using BimFlow.Core.Models;

namespace BimFlow.Revit.Infrastructure;

/// <summary>
/// Única classe que lê elementos do Revit e os transforma em <see cref="ElementInfo"/>.
/// Daqui para frente, todo o processamento acontece no Core, que é testável sem o Revit.
/// </summary>
internal static class ElementExtractor
{
    /// <summary>Categorias que o plugin analisa por padrão.</summary>
    public static readonly BuiltInCategory[] ModelCategories =
    [
        BuiltInCategory.OST_Walls,
        BuiltInCategory.OST_Floors,
        BuiltInCategory.OST_Roofs,
        BuiltInCategory.OST_Ceilings,
        BuiltInCategory.OST_Doors,
        BuiltInCategory.OST_Windows,
        BuiltInCategory.OST_Rooms,
        BuiltInCategory.OST_Columns,
        BuiltInCategory.OST_StructuralColumns,
        BuiltInCategory.OST_StructuralFraming,
        BuiltInCategory.OST_StructuralFoundation,
        BuiltInCategory.OST_Stairs,
        BuiltInCategory.OST_Railings,
        BuiltInCategory.OST_Furniture,
        BuiltInCategory.OST_PlumbingFixtures,
    ];

    public static IEnumerable<Element> Collect(Document doc, IEnumerable<BuiltInCategory>? categories = null)
    {
        var filter = new ElementMulticategoryFilter((categories ?? ModelCategories).ToList());
        return new FilteredElementCollector(doc)
            .WherePasses(filter)
            .WhereElementIsNotElementType()
            .Where(e => e.Category is not null && !IsUnplacedRoom(e));
    }

    public static IReadOnlyList<ElementInfo> Extract(Document doc, IEnumerable<BuiltInCategory>? categories = null) =>
        Collect(doc, categories).Select(e => ToInfo(e, doc)).ToList();

    public static ElementInfo ToInfo(Element element, Document doc)
    {
        double? area, volume, length;
        if (element is Room room)
        {
            area = room.Area.ToSquareMeters();
            volume = room.Volume > 0 ? room.Volume.ToCubicMeters() : null;
            length = null;
        }
        else
        {
            area = element.ComputedDouble(BuiltInParameter.HOST_AREA_COMPUTED)?.ToSquareMeters();
            volume = element.ComputedDouble(BuiltInParameter.HOST_VOLUME_COMPUTED)?.ToCubicMeters();
            length = element.ComputedDouble(BuiltInParameter.CURVE_ELEM_LENGTH)?.ToMeters();
        }

        return new ElementInfo(
            Id: element.Id.Value,
            Category: element.CategoryKey(),
            CategoryLabel: element.Category?.Name ?? "Sem categoria",
            Name: element.Name,
            TypeName: element.TypeName(doc),
            Level: element.LevelName(doc),
            Parameters: ReadParameters(element),
            MaterialCount: SafeMaterialCount(element),
            AreaM2: area,
            VolumeM3: volume,
            LengthM: length);
    }

    private static Dictionary<string, string?> ReadParameters(Element element)
    {
        var result = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (Parameter p in element.Parameters)
        {
            var name = p.Definition?.Name;
            if (string.IsNullOrEmpty(name)) continue;

            var value = p.StorageType == StorageType.String ? p.AsString() : p.AsValueString();

            // Nomes podem se repetir (parâmetro de projeto x compartilhado): fica o primeiro preenchido.
            if (!result.TryGetValue(name, out var existing) || string.IsNullOrWhiteSpace(existing))
                result[name] = value;
        }
        return result;
    }

    private static int SafeMaterialCount(Element element)
    {
        try
        {
            return element.GetMaterialIds(returnPaintMaterials: false).Count;
        }
        catch (Autodesk.Revit.Exceptions.ApplicationException)
        {
            return 0; // alguns elementos não suportam consulta de material
        }
    }

    /// <summary>Ambientes "não colocados" ou sem área não interessam para nenhuma ferramenta.</summary>
    private static bool IsUnplacedRoom(Element e) => e is Room r && (r.Location is null || r.Area <= 0);
}
