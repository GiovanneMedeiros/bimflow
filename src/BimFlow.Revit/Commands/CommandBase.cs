using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using BimFlow.Core.Validation;

namespace BimFlow.Revit.Commands;

/// <summary>
/// Base dos comandos: garante que existe um projeto aberto e transforma qualquer exceção
/// em uma mensagem amigável, em vez de derrubar o Revit com um erro genérico.
/// </summary>
[Transaction(TransactionMode.Manual)]
public abstract class CommandBase : IExternalCommand
{
    protected const string Title = "BimFlow";

    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var uidoc = commandData.Application.ActiveUIDocument;
        if (uidoc?.Document is not { IsFamilyDocument: false } doc)
        {
            TaskDialog.Show(Title, "Abra um projeto (não uma família) para usar esta ferramenta.");
            return Result.Cancelled;
        }

        try
        {
            return Run(uidoc, doc);
        }
        catch (Autodesk.Revit.Exceptions.OperationCanceledException)
        {
            return Result.Cancelled;
        }
        catch (RuleConfigurationException ex)
        {
            TaskDialog.Show(Title, $"Problema no arquivo de regras (rules.json):\n\n{ex.Message}");
            return Result.Failed;
        }
        catch (Exception ex)
        {
            message = ex.Message;
            TaskDialog.Show(Title, $"Não foi possível concluir a operação.\n\n{ex.Message}");
            return Result.Failed;
        }
    }

    protected abstract Result Run(UIDocument uidoc, Document doc);

    protected static bool Confirm(string instruction, string content)
    {
        var dialog = new TaskDialog(Title)
        {
            MainInstruction = instruction,
            MainContent = content,
            CommonButtons = TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No,
            DefaultButton = TaskDialogResult.Yes,
        };
        return dialog.Show() == TaskDialogResult.Yes;
    }
}
