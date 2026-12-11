namespace BimFlow.Core.Models;

/// <summary>
/// Retrato de um elemento do modelo, já convertido para unidades métricas.
/// O add-in do Revit preenche este objeto; o restante do sistema nunca toca na API do Revit.
/// </summary>
/// <param name="Id">Id do elemento no Revit.</param>
/// <param name="Category">
/// Chave da categoria independente de idioma (ex.: "OST_Walls").
/// Usar a chave evita que as regras quebrem entre um Revit em português e um em inglês.
/// </param>
/// <param name="CategoryLabel">Nome da categoria como aparece na interface (ex.: "Paredes").</param>
/// <param name="Name">Nome da instância.</param>
/// <param name="TypeName">Nome do tipo/família.</param>
/// <param name="Level">Nome do pavimento, quando houver.</param>
/// <param name="Parameters">Parâmetros lidos do elemento (nome → valor formatado).</param>
/// <param name="MaterialCount">Quantidade de materiais atribuídos.</param>
/// <param name="AreaM2">Área em m².</param>
/// <param name="VolumeM3">Volume em m³.</param>
/// <param name="LengthM">Comprimento em m.</param>
public sealed record ElementInfo(
    long Id,
    string Category,
    string CategoryLabel,
    string Name,
    string? TypeName = null,
    string? Level = null,
    IReadOnlyDictionary<string, string?>? Parameters = null,
    int MaterialCount = 0,
    double? AreaM2 = null,
    double? VolumeM3 = null,
    double? LengthM = null)
{
    public IReadOnlyDictionary<string, string?> Parameters { get; init; } =
        Parameters ?? new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

    /// <summary>Retorna o valor do primeiro parâmetro preenchido entre os nomes informados.</summary>
    public string? GetParameter(params string[] names)
    {
        foreach (var name in names)
        {
            if (Parameters.TryGetValue(name, out var value) && !string.IsNullOrWhiteSpace(value))
                return value;
        }
        return null;
    }

    /// <summary>Indica se o elemento possui ao menos um dos parâmetros informados (mesmo vazio).</summary>
    public bool HasParameter(params string[] names) => names.Any(Parameters.ContainsKey);
}
