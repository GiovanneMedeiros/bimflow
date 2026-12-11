using BimFlow.Core.Models;
using BimFlow.Core.Validation;
using static BimFlow.Core.Tests.TestData;

namespace BimFlow.Core.Tests;

public class ValidationTests
{
    [Fact]
    public void MaterialRequired_flags_only_elements_without_material()
    {
        var ok = Wall(materials: 2);
        var bad = Wall(materials: 0);
        var rule = new MaterialRequiredRule("BF001", ["OST_Walls"]);

        var issues = rule.Check([ok, bad]).ToList();

        var issue = Assert.Single(issues);
        Assert.Equal(bad.Id, issue.ElementId);
        Assert.Equal(Severity.Error, issue.Severity);
    }

    [Fact]
    public void Rule_ignores_categories_it_does_not_apply_to()
    {
        var doorWithoutMaterial = Door("P01");
        var rule = new MaterialRequiredRule("BF001", ["OST_Walls"]);

        Assert.Empty(rule.Check([doorWithoutMaterial]));
    }

    [Fact]
    public void Category_match_uses_language_independent_key()
    {
        // A regra é escrita com OST_Walls e funciona mesmo com o rótulo em português.
        var rule = new MaterialRequiredRule("BF001", ["ost_walls"]);
        Assert.True(rule.AppliesTo(Wall()));
    }

    [Theory]
    [InlineData("P01", 0)]
    [InlineData("", 1)]
    [InlineData("   ", 1)]
    [InlineData(null, 1)]
    public void RequiredParameter_accepts_alternative_names(string? mark, int expectedIssues)
    {
        var rule = new RequiredParameterRule("BF002", ["Mark", "Marca"], ["OST_Doors"]);
        Assert.Equal(expectedIssues, rule.Check([Door(mark)]).Count());
    }

    [Fact]
    public void UniqueParameter_reports_every_duplicated_element()
    {
        var a = Door("P01");
        var b = Door("P01 ");
        var c = Door("P02");
        var rule = new UniqueParameterRule("BF003", ["Marca"], ["OST_Doors"]);

        var issues = rule.Check([a, b, c]).ToList();

        Assert.Equal(2, issues.Count);
        Assert.Contains(issues, i => i.ElementId == a.Id);
        Assert.Contains(issues, i => i.ElementId == b.Id);
        Assert.DoesNotContain(issues, i => i.ElementId == c.Id);
    }

    [Fact]
    public void UniqueParameter_ignores_empty_values()
    {
        var rule = new UniqueParameterRule("BF003", ["Marca"], ["OST_Doors"]);
        Assert.Empty(rule.Check([Door(null), Door(null), Door("")]));
    }

    [Theory]
    [InlineData("P1 - 80x210", true)]
    [InlineData("J2 - 120 X 100", true)]
    [InlineData("Porta simples", false)]
    public void NamingPattern_checks_type_name(string typeName, bool valid)
    {
        var rule = new NamingPatternRule("BF004", @"\d{2,3}\s*[xX]\s*\d{2,3}", NamingTarget.TypeName, ["OST_Doors"], hint: "Use dimensões.");
        var issues = rule.Check([Door("P01", typeName)]).ToList();

        Assert.Equal(valid, issues.Count == 0);
        if (!valid) Assert.Contains("Use dimensões.", issues[0].Message);
    }

    [Fact]
    public void Engine_sorts_errors_first_and_builds_summary()
    {
        var engine = new ValidationEngine(RuleSetLoader.Default());
        var elements = new List<ElementInfo>
        {
            Wall(materials: 0),          // BF001 erro
            Door(null, "Porta simples"), // BF002 aviso + BF004 aviso
            Door("P01"),
            Room("Sala"),
        };

        var report = engine.Run(elements);

        Assert.False(report.IsClean);
        Assert.Equal(1, report.ErrorCount);
        Assert.Equal(2, report.WarningCount);
        Assert.Equal(Severity.Error, report.Issues[0].Severity);
        Assert.Equal(2, report.AffectedElementIds.Count);
        Assert.Equal(4, report.ElementsChecked);
        Assert.Contains("3 problema(s)", report.Summary);
    }

    [Fact]
    public void Engine_reports_clean_model()
    {
        var report = new ValidationEngine(RuleSetLoader.Default()).Run([Wall(), Door("P01"), Room("Cozinha")]);

        Assert.True(report.IsClean);
        Assert.StartsWith("Nenhum problema", report.Summary);
    }

    [Fact]
    public void Engine_rejects_duplicated_rule_codes()
    {
        Assert.Throws<ArgumentException>(() => new ValidationEngine(
        [
            new MaterialRequiredRule("X", null),
            new MaterialRequiredRule("X", null),
        ]));
    }
}
