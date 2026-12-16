using System.ComponentModel;
using BimFlow.Core.Bridge;
using ModelContextProtocol.Server;

namespace BimFlow.Mcp;

/// <summary>
/// Ferramentas que o agente de IA pode usar. As descrições são lidas pelo modelo,
/// então elas explicam quando usar cada ferramenta e o que esperar.
/// </summary>
[McpServerToolType]
public sealed class RevitTools(BridgeClient bridge)
{
    [McpServerTool(Name = "revit_model_summary", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Resumo do projeto aberto no Revit: nome, pavimentos, número de pranchas e quantidade de elementos por categoria. Bom ponto de partida para qualquer pergunta sobre o modelo.")]
    public Task<string> ModelSummary(CancellationToken ct) =>
        bridge.CallAsync(BridgeCommands.ModelSummary, null, ct);

    [McpServerTool(Name = "revit_list_levels", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Lista os pavimentos (níveis) do modelo com a elevação em metros, de baixo para cima.")]
    public Task<string> ListLevels(CancellationToken ct) =>
        bridge.CallAsync(BridgeCommands.ListLevels, null, ct);

    [McpServerTool(Name = "revit_count_elements", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Conta elementos de uma categoria, com total por pavimento e por tipo. Ex.: quantas portas existem no 2º pavimento.")]
    public Task<string> CountElements(
        [Description("Categoria em português ou inglês: paredes, portas, janelas, pisos, pilares, vigas, ambientes, escadas...")] string category,
        [Description("Opcional. Parte do nome do pavimento para filtrar, ex.: 'térreo' ou '2'.")] string? level,
        CancellationToken ct) =>
        bridge.CallAsync(BridgeCommands.CountElements, new { category, level }, ct);

    [McpServerTool(Name = "revit_validate_model", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Verifica o modelo contra as regras de padrão do escritório (material definido, marcas preenchidas e únicas, nomenclatura de tipos, ambientes nomeados). Retorna os problemas encontrados e o caminho do relatório CSV.")]
    public Task<string> ValidateModel(CancellationToken ct) =>
        bridge.CallAsync(BridgeCommands.ValidateModel, null, ct);

    [McpServerTool(Name = "revit_get_quantities", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Quantitativos do modelo: contagem, área (m²), volume (m³) e comprimento (m) por categoria, tipo e pavimento. Também gera um CSV para o Excel.")]
    public Task<string> GetQuantities(
        [Description("Opcional. Limita a uma categoria, ex.: 'paredes' ou 'pisos'.")] string? category,
        CancellationToken ct) =>
        bridge.CallAsync(BridgeCommands.GetQuantities, new { category }, ct);

    [McpServerTool(Name = "revit_create_sheets", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Cria uma prancha com planta baixa para cada pavimento que ainda não tem. ALTERA O MODELO. Sempre chame primeiro com dry_run=true, mostre o plano ao usuário e só use dry_run=false depois que ele confirmar.")]
    public Task<string> CreateSheets(
        [Description("true = só simula e mostra o que seria criado (padrão). false = cria de verdade.")] bool dry_run = true,
        [Description("Opcional. Prefixo do número da prancha, ex.: 'ARQ-' (padrão) ou 'EST-'.")] string? prefix = null,
        CancellationToken ct = default) =>
        bridge.CallAsync(BridgeCommands.CreateSheets, new { dry_run, prefix }, ct);

    [McpServerTool(Name = "revit_number_rooms", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("Numera os ambientes por pavimento, na ordem de leitura da planta (101, 102...). ALTERA O MODELO. Sempre chame primeiro com dry_run=true, mostre as mudanças ao usuário e só use dry_run=false depois que ele confirmar.")]
    public Task<string> NumberRooms(
        [Description("true = só simula (padrão). false = aplica a numeração.")] bool dry_run = true,
        [Description("Opcional. Formato do número com {level} e {seq}, ex.: '{level}{seq:00}' (padrão) ou 'AMB-{level}.{seq:00}'.")] string? format = null,
        CancellationToken ct = default) =>
        bridge.CallAsync(BridgeCommands.NumberRooms, new { dry_run, format }, ct);

    [McpServerTool(Name = "revit_select_elements", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Seleciona e mostra no Revit os elementos com os ids informados. Útil depois de uma verificação, para o usuário ver onde estão os problemas.")]
    public Task<string> SelectElements(
        [Description("Lista de ids de elementos do Revit.")] long[] ids,
        CancellationToken ct) =>
        bridge.CallAsync(BridgeCommands.SelectElements, new { ids }, ct);
}
