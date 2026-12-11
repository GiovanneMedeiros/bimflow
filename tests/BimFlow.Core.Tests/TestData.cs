using BimFlow.Core.Models;

namespace BimFlow.Core.Tests;

/// <summary>Fábrica de elementos falsos, para os testes ficarem curtos e legíveis.</summary>
internal static class TestData
{
    private static long _nextId = 1000;

    public static ElementInfo Wall(int materials = 1, string type = "Parede 15cm", string level = "Térreo", double area = 10, double volume = 1.5) =>
        new(++_nextId, "OST_Walls", "Paredes", "Parede", type, level, MaterialCount: materials, AreaM2: area, VolumeM3: volume);

    public static ElementInfo Door(string? mark, string type = "P1 - 80x210", string level = "Térreo") =>
        new(++_nextId, "OST_Doors", "Portas", "Porta", type, level, Params(("Marca", mark)));

    public static ElementInfo Room(string? name, string level = "Térreo") =>
        new(++_nextId, "OST_Rooms", "Ambientes", name ?? "", null, level, Params(("Nome", name)));

    public static Dictionary<string, string?> Params(params (string Name, string? Value)[] values) =>
        values.ToDictionary(v => v.Name, v => v.Value, StringComparer.OrdinalIgnoreCase);
}
