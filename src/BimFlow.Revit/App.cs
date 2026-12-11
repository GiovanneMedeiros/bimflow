using System.Reflection;
using Autodesk.Revit.UI;
using BimFlow.Revit.Bridge;
using BimFlow.Revit.Commands;

namespace BimFlow.Revit;

/// <summary>Ponto de entrada do add-in: monta a aba "BimFlow" na faixa de opções do Revit.</summary>
public sealed class App : IExternalApplication
{
    private const string TabName = "BimFlow";
    private static PushButton? _agentButton;
    private static RevitRequestQueue? _queue;

    internal static BridgeServer? Bridge { get; private set; }

    public Result OnStartup(UIControlledApplication application)
    {
        // O ExternalEvent precisa ser criado aqui, na thread do Revit.
        _queue = new RevitRequestQueue(BridgeCommandRouter.Handle);
        _queue.Initialize();
        Bridge = new BridgeServer(_queue);

        application.CreateRibbonTab(TabName);
        var assembly = Assembly.GetExecutingAssembly().Location;

        var automation = application.CreateRibbonPanel(TabName, "Automação");
        Add<GenerateSheetsCommand>(automation, assembly, "Gerar\nPranchas",
            "Cria uma prancha com planta baixa para cada pavimento que ainda não tem.");
        Add<NumberRoomsCommand>(automation, assembly, "Numerar\nAmbientes",
            "Numera os ambientes por pavimento, na ordem de leitura da planta (101, 102...).");

        var quality = application.CreateRibbonPanel(TabName, "Qualidade");
        Add<ValidateModelCommand>(quality, assembly, "Verificar\nModelo",
            "Confere o modelo contra as regras do rules.json e seleciona os elementos com problema.");
        Add<ExportQuantitiesCommand>(quality, assembly, "Exportar\nQuantitativos",
            "Gera um CSV com áreas, volumes, comprimentos e contagens, pronto para o Excel.");

        var ai = application.CreateRibbonPanel(TabName, "IA");
        _agentButton = Add<ToggleAgentCommand>(ai, assembly, "Agente IA\n(desligado)",
            "Permite que um agente de IA (ex.: Claude, via MCP) consulte e opere este modelo. Funciona só nesta máquina.");

        return Result.Succeeded;
    }

    public Result OnShutdown(UIControlledApplication application)
    {
        Bridge?.Dispose();
        _queue?.Dispose();
        return Result.Succeeded;
    }

    internal static void RefreshAgentButton()
    {
        if (_agentButton is not null)
            _agentButton.ItemText = Bridge?.IsRunning == true ? "Agente IA\n(ligado)" : "Agente IA\n(desligado)";
    }

    private static PushButton Add<TCommand>(RibbonPanel panel, string assembly, string text, string tooltip)
        where TCommand : IExternalCommand
    {
        var type = typeof(TCommand);
        var data = new PushButtonData(type.Name, text, assembly, type.FullName) { ToolTip = tooltip };
        return (PushButton)panel.AddItem(data);
    }
}
