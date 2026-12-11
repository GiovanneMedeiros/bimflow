using System.Globalization;
using System.Text;

namespace BimFlow.Core.Models;

/// <summary>
/// Traduz nomes "humanos" de categoria (em português ou inglês) para a chave do Revit.
/// Usado principalmente pelo agente de IA: o usuário pergunta "quantas portas?" e o agente
/// manda "portas", que vira "OST_Doors".
/// </summary>
public static class CategoryAliases
{
    private static readonly Dictionary<string, string> Map = Build(new()
    {
        ["OST_Walls"] = ["parede", "paredes", "wall", "walls"],
        ["OST_Floors"] = ["piso", "pisos", "laje", "lajes", "floor", "floors"],
        ["OST_Roofs"] = ["telhado", "telhados", "cobertura", "coberturas", "roof", "roofs"],
        ["OST_Ceilings"] = ["forro", "forros", "teto", "tetos", "ceiling", "ceilings"],
        ["OST_Doors"] = ["porta", "portas", "door", "doors"],
        ["OST_Windows"] = ["janela", "janelas", "window", "windows"],
        ["OST_Rooms"] = ["ambiente", "ambientes", "sala", "salas", "comodo", "comodos", "room", "rooms"],
        ["OST_Columns"] = ["pilar arquitetonico", "pilares arquitetonicos", "column", "columns"],
        ["OST_StructuralColumns"] = ["pilar", "pilares", "structural column", "structural columns"],
        ["OST_StructuralFraming"] = ["viga", "vigas", "beam", "beams", "framing"],
        ["OST_StructuralFoundation"] = ["fundacao", "fundacoes", "sapata", "sapatas", "foundation", "foundations"],
        ["OST_Stairs"] = ["escada", "escadas", "stair", "stairs"],
        ["OST_Railings"] = ["guarda-corpo", "guarda-corpos", "corrimao", "railing", "railings"],
        ["OST_Furniture"] = ["mobiliario", "movel", "moveis", "furniture"],
        ["OST_PlumbingFixtures"] = ["louca", "loucas", "peca sanitaria", "pecas sanitarias", "plumbing fixture", "plumbing fixtures"],
        ["OST_Sheets"] = ["prancha", "pranchas", "folha", "folhas", "sheet", "sheets"],
        ["OST_Levels"] = ["nivel", "niveis", "pavimento", "pavimentos", "level", "levels"],
    });

    /// <summary>Todas as chaves de categoria conhecidas.</summary>
    public static IReadOnlyCollection<string> KnownKeys => Map.Values.Distinct().ToList();

    /// <summary>
    /// Resolve um nome para a chave do Revit. Aceita a própria chave ("OST_Doors"),
    /// singular/plural, com ou sem acento, maiúsculas ou minúsculas.
    /// </summary>
    public static bool TryResolve(string? input, out string key)
    {
        key = string.Empty;
        if (string.IsNullOrWhiteSpace(input)) return false;

        var trimmed = input.Trim();
        if (trimmed.StartsWith("OST_", StringComparison.OrdinalIgnoreCase))
        {
            key = "OST_" + trimmed[4..];
            return true;
        }

        return Map.TryGetValue(Normalize(trimmed), out key!);
    }

    /// <summary>Remove acentos, baixa a caixa e colapsa espaços.</summary>
    public static string Normalize(string text)
    {
        var decomposed = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        }
        return string.Join(' ', sb.ToString().Normalize(NormalizationForm.FormC)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    private static Dictionary<string, string> Build(Dictionary<string, string[]> source)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (key, aliases) in source)
            foreach (var alias in aliases)
                map[Normalize(alias)] = key;
        return map;
    }
}
