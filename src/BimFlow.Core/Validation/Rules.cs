using System.Text.RegularExpressions;
using BimFlow.Core.Models;

namespace BimFlow.Core.Validation;

/// <summary>
/// Uma regra recebe a lista inteira de elementos. Isso permite regras por elemento
/// (ex.: "toda parede tem material") e regras entre elementos (ex.: "Marca não pode repetir").
/// </summary>
public interface IValidationRule
{
    string Code { get; }
    string Description { get; }
    Severity Severity { get; }
    IEnumerable<ValidationIssue> Check(IReadOnlyList<ElementInfo> elements);
}

/// <summary>Base para regras que olham um elemento por vez, filtradas por categoria.</summary>
public abstract class ElementRule : IValidationRule
{
    private readonly HashSet<string> _categories;

    protected ElementRule(string code, string description, Severity severity, IEnumerable<string>? categories)
    {
        if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("Código da regra é obrigatório.", nameof(code));
        Code = code;
        Description = description;
        Severity = severity;
        _categories = new HashSet<string>(categories ?? [], StringComparer.OrdinalIgnoreCase);
    }

    public string Code { get; }
    public string Description { get; }
    public Severity Severity { get; }

    /// <summary>Categorias às quais a regra se aplica. Vazio = todas.</summary>
    public IReadOnlyCollection<string> Categories => _categories;

    public bool AppliesTo(ElementInfo element) => _categories.Count == 0 || _categories.Contains(element.Category);

    public IEnumerable<ValidationIssue> Check(IReadOnlyList<ElementInfo> elements) =>
        elements.Where(AppliesTo)
                .Select(e => (Element: e, Message: Evaluate(e)))
                .Where(x => x.Message is not null)
                .Select(x => Issue(x.Element, x.Message!));

    /// <summary>Retorna a mensagem de erro, ou null se o elemento passou.</summary>
    protected abstract string? Evaluate(ElementInfo element);

    protected ValidationIssue Issue(ElementInfo e, string message) =>
        new(e.Id, e.CategoryLabel, e.Name, Code, message, Severity);
}

/// <summary>O elemento precisa ter pelo menos um material atribuído.</summary>
public sealed class MaterialRequiredRule(string code, IEnumerable<string>? categories, Severity severity = Severity.Error)
    : ElementRule(code, "Elemento deve ter material definido", severity, categories)
{
    protected override string? Evaluate(ElementInfo element) =>
        element.MaterialCount > 0 ? null : "Sem material atribuído.";
}

/// <summary>
/// Um parâmetro precisa estar preenchido. Aceita nomes alternativos porque o mesmo
/// parâmetro muda de nome conforme o idioma do Revit (ex.: "Mark" / "Marca").
/// </summary>
public sealed class RequiredParameterRule : ElementRule
{
    private readonly string[] _parameterNames;

    public RequiredParameterRule(string code, IEnumerable<string> parameterNames, IEnumerable<string>? categories, Severity severity = Severity.Warning)
        : base(code, "Parâmetro obrigatório preenchido", severity, categories)
    {
        _parameterNames = parameterNames.Where(n => !string.IsNullOrWhiteSpace(n)).ToArray();
        if (_parameterNames.Length == 0)
            throw new ArgumentException("Informe ao menos um nome de parâmetro.", nameof(parameterNames));
    }

    public IReadOnlyList<string> ParameterNames => _parameterNames;

    protected override string? Evaluate(ElementInfo element) =>
        element.GetParameter(_parameterNames) is null
            ? $"Parâmetro \"{_parameterNames[0]}\" vazio ou inexistente."
            : null;
}

public enum NamingTarget
{
    Name,
    TypeName,
}

/// <summary>O nome (ou o nome do tipo) precisa seguir um padrão (expressão regular).</summary>
public sealed class NamingPatternRule : ElementRule
{
    private readonly Regex _regex;

    public NamingPatternRule(string code, string pattern, NamingTarget target, IEnumerable<string>? categories, Severity severity = Severity.Warning, string? hint = null)
        : base(code, "Nomenclatura dentro do padrão", severity, categories)
    {
        // Timeout protege o Revit de um regex mal escrito no arquivo de configuração.
        _regex = new Regex(pattern, RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(200));
        Target = target;
        Hint = hint;
    }

    public NamingTarget Target { get; }
    public string Pattern => _regex.ToString();
    public string? Hint { get; }

    protected override string? Evaluate(ElementInfo element)
    {
        var value = Target == NamingTarget.Name ? element.Name : element.TypeName;
        if (value is not null && _regex.IsMatch(value)) return null;

        var label = Target == NamingTarget.Name ? "Nome" : "Tipo";
        var message = $"{label} \"{value ?? "(vazio)"}\" fora do padrão.";
        return Hint is null ? message : $"{message} {Hint}";
    }
}

/// <summary>
/// Um parâmetro não pode se repetir entre elementos da mesma categoria
/// (ex.: duas portas com a mesma Marca geram erro no quadro de esquadrias).
/// </summary>
public sealed class UniqueParameterRule : IValidationRule
{
    private readonly string[] _parameterNames;
    private readonly HashSet<string> _categories;

    public UniqueParameterRule(string code, IEnumerable<string> parameterNames, IEnumerable<string>? categories, Severity severity = Severity.Error)
    {
        Code = code;
        Severity = severity;
        _parameterNames = parameterNames.ToArray();
        if (_parameterNames.Length == 0)
            throw new ArgumentException("Informe ao menos um nome de parâmetro.", nameof(parameterNames));
        _categories = new HashSet<string>(categories ?? [], StringComparer.OrdinalIgnoreCase);
    }

    public string Code { get; }
    public string Description => "Valor de parâmetro não pode se repetir";
    public Severity Severity { get; }

    public IEnumerable<ValidationIssue> Check(IReadOnlyList<ElementInfo> elements)
    {
        var duplicates = elements
            .Where(e => _categories.Count == 0 || _categories.Contains(e.Category))
            .Select(e => (Element: e, Value: e.GetParameter(_parameterNames)))
            .Where(x => x.Value is not null)
            .GroupBy(x => (x.Element.Category, Value: x.Value!.Trim()), x => x.Element)
            .Where(g => g.Count() > 1);

        foreach (var group in duplicates)
        {
            var count = group.Count();
            foreach (var element in group)
            {
                yield return new ValidationIssue(
                    element.Id, element.CategoryLabel, element.Name, Code,
                    $"\"{_parameterNames[0]}\" = \"{group.Key.Value}\" repetido em {count} elementos.",
                    Severity);
            }
        }
    }
}
