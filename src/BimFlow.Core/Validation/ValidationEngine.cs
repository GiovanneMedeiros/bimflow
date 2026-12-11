using BimFlow.Core.Models;

namespace BimFlow.Core.Validation;

/// <summary>Executa um conjunto de regras sobre os elementos do modelo.</summary>
public sealed class ValidationEngine
{
    private readonly IReadOnlyList<IValidationRule> _rules;

    public ValidationEngine(IEnumerable<IValidationRule> rules)
    {
        _rules = rules.ToList();
        var duplicated = _rules.GroupBy(r => r.Code).FirstOrDefault(g => g.Count() > 1);
        if (duplicated is not null)
            throw new ArgumentException($"Código de regra duplicado: {duplicated.Key}", nameof(rules));
    }

    public IReadOnlyList<IValidationRule> Rules => _rules;

    public ValidationReport Run(IEnumerable<ElementInfo> elements)
    {
        var list = elements as IReadOnlyList<ElementInfo> ?? elements.ToList();

        var issues = _rules
            .SelectMany(rule => rule.Check(list))
            .OrderByDescending(i => i.Severity)
            .ThenBy(i => i.RuleCode, StringComparer.Ordinal)
            .ThenBy(i => i.ElementId)
            .ToList();

        return new ValidationReport(issues, list.Count, _rules.Select(r => r.Code).ToList());
    }
}
