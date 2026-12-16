using System.Reflection;
using BimFlow.Mcp;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace BimFlow.Core.Tests;

/// <summary>
/// Confere o que o servidor MCP anuncia aos clientes de IA. As anotações são o que um cliente
/// usa para decidir se avisa o usuário antes de chamar uma ferramenta.
/// </summary>
public class McpToolsTests
{
    private static readonly Dictionary<string, Tool> Tools = typeof(RevitTools)
        .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
        .Where(m => m.GetCustomAttribute<McpServerToolAttribute>() is not null)
        .Select(m => McpServerTool.Create(m, _ => new RevitTools(new BridgeClient(0))).ProtocolTool)
        .ToDictionary(t => t.Name);

    [Fact]
    public void ExpoeExatamenteAsOitoFerramentas()
    {
        string[] esperadas =
        [
            "revit_count_elements", "revit_create_sheets", "revit_get_quantities", "revit_list_levels",
            "revit_model_summary", "revit_number_rooms", "revit_select_elements", "revit_validate_model",
        ];
        Assert.Equal(esperadas, Tools.Keys.Order(StringComparer.Ordinal));
    }

    [Theory]
    //          ferramenta               readOnly destructive idempotent
    [InlineData("revit_model_summary",   true,    false,      true)]
    [InlineData("revit_list_levels",     true,    false,      true)]
    [InlineData("revit_count_elements",  true,    false,      true)]
    // Estas duas não mudam o modelo, mas cada chamada pode gravar um novo CSV em disco.
    [InlineData("revit_validate_model",  false,   false,      false)]
    [InlineData("revit_get_quantities",  false,   false,      false)]
    // Só adiciona pranchas, e apenas para pavimentos que ainda não têm.
    [InlineData("revit_create_sheets",   false,   false,      true)]
    // Sobrescreve números de ambientes já existentes.
    [InlineData("revit_number_rooms",    false,   true,       true)]
    // Muda a seleção na tela, não o modelo.
    [InlineData("revit_select_elements", false,   false,      true)]
    public void DeclaraAsAnotacoesCorretas(string nome, bool readOnly, bool destructive, bool idempotent)
    {
        var a = Tools[nome].Annotations;

        Assert.NotNull(a);
        Assert.Equal(readOnly, a.ReadOnlyHint);
        Assert.Equal(destructive, a.DestructiveHint);
        Assert.Equal(idempotent, a.IdempotentHint);
        Assert.Equal(false, a.OpenWorldHint); // tudo fala só com o Revit local
    }

    [Theory]
    [InlineData("revit_create_sheets")]
    [InlineData("revit_number_rooms")]
    public void FerramentasQueAlteramOModeloSimulamPorPadrao(string nome)
    {
        var dryRun = Tools[nome].InputSchema.GetProperty("properties").GetProperty("dry_run");
        Assert.True(dryRun.GetProperty("default").GetBoolean());
    }
}
