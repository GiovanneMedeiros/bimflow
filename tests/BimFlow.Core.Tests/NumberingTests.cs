using BimFlow.Core.Numbering;

namespace BimFlow.Core.Tests;

public class NumberingTests
{
    [Fact]
    public void Numbers_in_reading_order_top_to_bottom_left_to_right()
    {
        // Planta (Y para cima):
        //   [A]  [B]       linha de cima (Y≈10)
        //   [C]  [D]  [E]  linha de baixo (Y≈2)
        var items = new[]
        {
            new NumberingItem(5, "Térreo", X: 9, Y: 2.3),  // E
            new NumberingItem(1, "Térreo", X: 0, Y: 10),   // A
            new NumberingItem(4, "Térreo", X: 5, Y: 1.8),  // D
            new NumberingItem(2, "Térreo", X: 5, Y: 10.4), // B
            new NumberingItem(3, "Térreo", X: 0, Y: 2),    // C
        };

        var result = NumberingPlanner.Plan(items);

        Assert.Equal(new long[] { 1, 2, 3, 4, 5 }, result.Assignments.Select(a => a.Id));
        Assert.Equal(new[] { "101", "102", "103", "104", "105" }, result.Assignments.Select(a => a.NewNumber));
    }

    [Fact]
    public void Uses_level_order_and_custom_level_codes()
    {
        var items = new[]
        {
            new NumberingItem(1, "Superior", 0, 0),
            new NumberingItem(2, "Térreo", 0, 0),
            new NumberingItem(3, "Térreo", 5, 0),
        };
        var options = new NumberingOptions
        {
            Format = "{level}-{seq:000}",
            LevelOrder = ["Térreo", "Superior"],
            LevelCodes = new Dictionary<string, string> { ["Térreo"] = "T", ["Superior"] = "S" },
        };

        var numbers = NumberingPlanner.Plan(items, options).Assignments.ToDictionary(a => a.Id, a => a.NewNumber);

        Assert.Equal("T-001", numbers[2]);
        Assert.Equal("T-002", numbers[3]);
        Assert.Equal("S-001", numbers[1]);
    }

    [Fact]
    public void Reports_only_items_whose_number_changes()
    {
        var items = new[]
        {
            new NumberingItem(1, "Térreo", 0, 0, CurrentNumber: "101"),
            new NumberingItem(2, "Térreo", 5, 0, CurrentNumber: "999"),
        };

        var change = Assert.Single(NumberingPlanner.Plan(items).Changes);

        Assert.Equal(2, change.Id);
        Assert.Equal("999", change.OldNumber);
        Assert.Equal("102", change.NewNumber);
    }

    [Fact]
    public void Rejects_format_that_would_repeat_numbers_across_levels()
    {
        var items = new[] { new NumberingItem(1, "A", 0, 0), new NumberingItem(2, "B", 0, 0) };
        var ex = Assert.Throws<InvalidOperationException>(() => NumberingPlanner.Plan(items, new NumberingOptions { Format = "AMB-{seq}" }));
        Assert.Contains("repetidos", ex.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{level}")]
    public void Rejects_format_without_sequence(string format)
    {
        Assert.Throws<ArgumentException>(() => NumberingPlanner.Plan([], new NumberingOptions { Format = format }));
    }

    [Theory]
    [InlineData("{level}{seq:00}", "2", 7, "207")]
    [InlineData("AMB {seq}", "2", 7, "AMB 7")]
    [InlineData("{LEVEL}.{SEQ:000}", "T", 12, "T.012")]
    public void Render_replaces_tokens(string format, string level, int seq, string expected)
    {
        Assert.Equal(expected, NumberingPlanner.Render(format, level, seq));
    }
}
