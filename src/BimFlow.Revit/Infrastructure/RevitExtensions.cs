using Autodesk.Revit.DB;

namespace BimFlow.Revit.Infrastructure;

/// <summary>Atalhos para conversão de unidades e ids. O Revit trabalha internamente em pés.</summary>
internal static class RevitExtensions
{
    public static double ToMeters(this double feet) => UnitUtils.ConvertFromInternalUnits(feet, UnitTypeId.Meters);

    public static double ToSquareMeters(this double squareFeet) => UnitUtils.ConvertFromInternalUnits(squareFeet, UnitTypeId.SquareMeters);

    public static double ToCubicMeters(this double cubicFeet) => UnitUtils.ConvertFromInternalUnits(cubicFeet, UnitTypeId.CubicMeters);

    public static ElementId ToElementId(this long id) => new(id);

    /// <summary>Chave da categoria (ex.: "OST_Walls"), igual em qualquer idioma do Revit.</summary>
    public static string CategoryKey(this Element element) =>
        element.Category?.BuiltInCategory.ToString() ?? "OST_Unknown";

    public static bool TryParseCategory(string key, out BuiltInCategory category) =>
        Enum.TryParse(key, ignoreCase: true, out category) && category != BuiltInCategory.INVALID;

    /// <summary>
    /// Nome do pavimento do elemento. Paredes usam LevelId; famílias muitas vezes guardam
    /// o nível em um parâmetro.
    /// </summary>
    public static string? LevelName(this Element element, Document doc)
    {
        var id = element.LevelId;

        if (id == ElementId.InvalidElementId)
        {
            var parameter = element.get_Parameter(BuiltInParameter.FAMILY_LEVEL_PARAM)
                            ?? element.get_Parameter(BuiltInParameter.SCHEDULE_LEVEL_PARAM)
                            ?? element.get_Parameter(BuiltInParameter.INSTANCE_REFERENCE_LEVEL_PARAM);
            if (parameter is { StorageType: StorageType.ElementId })
                id = parameter.AsElementId();
        }

        return id == ElementId.InvalidElementId ? null : doc.GetElement(id)?.Name;
    }

    public static string? TypeName(this Element element, Document doc)
    {
        var typeId = element.GetTypeId();
        return typeId == ElementId.InvalidElementId ? null : doc.GetElement(typeId)?.Name;
    }

    public static double? ComputedDouble(this Element element, BuiltInParameter parameter)
    {
        var p = element.get_Parameter(parameter);
        return p is { HasValue: true, StorageType: StorageType.Double } ? p.AsDouble() : null;
    }
}
