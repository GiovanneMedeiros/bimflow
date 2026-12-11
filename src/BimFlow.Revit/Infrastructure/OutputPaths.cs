using System.Reflection;
using Autodesk.Revit.DB;

namespace BimFlow.Revit.Infrastructure;

internal static class OutputPaths
{
    /// <summary>Relatórios ficam em Documentos\BimFlow.</summary>
    public static string ReportsFolder
    {
        get
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "BimFlow");
            Directory.CreateDirectory(folder);
            return folder;
        }
    }

    /// <summary>Arquivo de regras ao lado da DLL do add-in.</summary>
    public static string RulesFile =>
        Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!, "rules.json");

    public static string NewReportPath(Document doc, string kind)
    {
        var title = string.Concat((string.IsNullOrWhiteSpace(doc.Title) ? "modelo" : doc.Title)
            .Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
        return Path.Combine(ReportsFolder, $"{kind}_{title}_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
    }
}
