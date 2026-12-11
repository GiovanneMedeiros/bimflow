using BimFlow.Core.Models;
using BimFlow.Core.Sheets;

namespace BimFlow.Core.Tests;

public class SheetPlannerTests
{
    private static readonly LevelInfo[] Levels =
    [
        new(3, "Cobertura", 6.0),
        new(1, "Térreo", 0.0),
        new(2, "Superior", 3.0),
    ];

    [Fact]
    public void Creates_one_sheet_per_level_ordered_by_elevation()
    {
        var plan = SheetPlanner.Plan(Levels, [], []);

        Assert.Equal(new[] { "ARQ-01", "ARQ-02", "ARQ-03" }, plan.ToCreate.Select(s => s.SheetNumber));
        Assert.Equal("PLANTA BAIXA - TÉRREO", plan.ToCreate[0].SheetName);
        Assert.Equal("BF - PLANTA - COBERTURA", plan.ToCreate[2].ViewName);
        Assert.Empty(plan.Skipped);
    }

    [Fact]
    public void Skips_numbers_already_used_in_the_project()
    {
        var plan = SheetPlanner.Plan(Levels, existingSheetNumbers: ["ARQ-01", "arq-03"], existingSheetNames: []);

        Assert.Equal(new[] { "ARQ-02", "ARQ-04", "ARQ-05" }, plan.ToCreate.Select(s => s.SheetNumber));
    }

    [Fact]
    public void Skips_levels_whose_sheet_already_exists()
    {
        var plan = SheetPlanner.Plan(Levels, [], existingSheetNames: ["Planta Baixa - Térreo"]);

        Assert.Equal(2, plan.ToCreate.Count);
        var skipped = Assert.Single(plan.Skipped);
        Assert.Equal("Térreo", skipped.LevelName);
        Assert.Equal("ARQ-01", plan.ToCreate[0].SheetNumber);
    }

    [Fact]
    public void Respects_custom_options()
    {
        var options = new SheetPlanOptions { NumberPrefix = "EST", NumberDigits = 3, Start = 10, NameTemplate = "FORMAS {level}", UpperCase = false };

        var first = SheetPlanner.Plan(Levels, [], [], options).ToCreate[0];

        Assert.Equal("EST010", first.SheetNumber);
        Assert.Equal("FORMAS Térreo", first.SheetName);
    }

    [Fact]
    public void Summary_is_human_readable()
    {
        Assert.Equal("3 prancha(s) a criar: ARQ-01, ARQ-02, ARQ-03.", SheetPlanner.Plan(Levels, [], []).Summary);
        Assert.Equal("Nenhuma prancha nova a criar.", SheetPlanner.Plan([], [], []).Summary);
    }
}
