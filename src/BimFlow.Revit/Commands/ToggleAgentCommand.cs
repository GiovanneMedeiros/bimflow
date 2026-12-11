using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace BimFlow.Revit.Commands;

/// <summary>Liga/desliga a ponte que deixa um agente de IA (via MCP) conversar com o Revit.</summary>
[Transaction(TransactionMode.Manual)]
public sealed class ToggleAgentCommand : CommandBase
{
    protected override Result Run(UIDocument uidoc, Document doc)
    {
        var bridge = App.Bridge ?? throw new InvalidOperationException("A ponte do agente não foi inicializada.");

        if (bridge.IsRunning)
        {
            bridge.Stop();
            TaskDialog.Show(Title, "Agente de IA desligado. O Revit não aceita mais comandos externos.");
        }
        else
        {
            bridge.Start();
            TaskDialog.Show(Title,
                $"Agente de IA ligado (somente nesta máquina, porta {bridge.Port}).\n\n" +
                "Agora abra o seu cliente de IA (ex.: Claude Desktop) com o servidor BimFlow.Mcp configurado e converse com o modelo.");
        }

        App.RefreshAgentButton();
        return Result.Succeeded;
    }
}
