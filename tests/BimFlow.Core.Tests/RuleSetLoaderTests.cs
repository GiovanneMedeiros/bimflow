using BimFlow.Core.Validation;

namespace BimFlow.Core.Tests;

public class RuleSetLoaderTests
{
    [Fact]
    public void Default_rules_load()
    {
        var rules = RuleSetLoader.Default();

        Assert.Equal(5, rules.Count);
        Assert.Contains(rules, r => r is NamingPatternRule { Target: NamingTarget.TypeName });
    }

    [Fact]
    public void Loads_rules_with_comments_and_case_insensitive_fields()
    {
        const string json = """
        {
          // comentários são permitidos
          "Rules": [
            { "Type": "RequiredParameter", "Code": "R1", "Parameters": ["Comentários"], "Severity": "error" },
          ]
        }
        """;

        var rule = Assert.IsType<RequiredParameterRule>(Assert.Single(RuleSetLoader.FromJson(json)));
        Assert.Equal(Severity.Error, rule.Severity);
        Assert.Equal("Comentários", rule.ParameterNames[0]);
    }

    [Theory]
    [InlineData("""{ "rules": [] }""", "nenhuma regra")]
    [InlineData("""{ "rules": [ { "type": "materialRequired" } ] }""", "\"code\" é obrigatório")]
    [InlineData("""{ "rules": [ { "type": "xyz", "code": "A" } ] }""", "desconhecido")]
    [InlineData("""{ "rules": [ { "type": "requiredParameter", "code": "A" } ] }""", "\"parameters\" é obrigatório")]
    [InlineData("""{ "rules": [ { "type": "namingPattern", "code": "A" } ] }""", "\"pattern\" é obrigatório")]
    [InlineData("""{ "rules": [ { "type": "namingPattern", "code": "A", "pattern": "([" } ] }""", "regra #1 (A)")]
    [InlineData("""não é json""", "inválido")]
    public void Invalid_configuration_gives_helpful_message(string json, string expected)
    {
        var ex = Assert.Throws<RuleConfigurationException>(() => RuleSetLoader.FromJson(json));
        Assert.Contains(expected, ex.Message);
    }
}
