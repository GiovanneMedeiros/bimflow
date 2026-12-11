using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BimFlow.Core.Bridge;

/// <summary>
/// Pedido enviado pelo servidor MCP ao add-in do Revit.
/// Uma linha JSON por mensagem, via TCP em 127.0.0.1.
/// </summary>
public sealed record BridgeRequest(string Id, string Token, string Command, JsonElement? Args = null);

/// <summary>Resposta do add-in.</summary>
public sealed record BridgeResponse(string Id, bool Ok, JsonElement? Result = null, string? Error = null)
{
    public static BridgeResponse Success(string id, object? result) =>
        new(id, true, JsonSerializer.SerializeToElement(result, BridgeProtocol.Json));

    public static BridgeResponse Failure(string id, string error) => new(id, false, null, error);
}

/// <summary>Comandos que o add-in entende.</summary>
public static class BridgeCommands
{
    public const string Ping = "ping";
    public const string ModelSummary = "model_summary";
    public const string ListLevels = "list_levels";
    public const string CountElements = "count_elements";
    public const string ValidateModel = "validate_model";
    public const string GetQuantities = "get_quantities";
    public const string CreateSheets = "create_sheets";
    public const string NumberRooms = "number_rooms";
    public const string SelectElements = "select_elements";

    /// <summary>Comandos que alteram o modelo. Exigem confirmação explícita (dry_run = false).</summary>
    public static readonly IReadOnlySet<string> Writes = new HashSet<string> { CreateSheets, NumberRooms };

    public static readonly IReadOnlySet<string> All = new HashSet<string>
    {
        Ping, ModelSummary, ListLevels, CountElements, ValidateModel, GetQuantities, CreateSheets, NumberRooms, SelectElements,
    };
}

public static class BridgeProtocol
{
    public const int DefaultPort = 5577;

    /// <summary>Tamanho máximo de uma mensagem. Evita que um cliente trave o Revit com lixo.</summary>
    public const int MaxMessageBytes = 1024 * 1024;

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        // Mantém acentos e "m²" legíveis para o agente de IA (canal é local, não é HTML).
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string Serialize<T>(T message) => JsonSerializer.Serialize(message, Json);

    public static BridgeRequest ParseRequest(string line)
    {
        if (Encoding.UTF8.GetByteCount(line) > MaxMessageBytes)
            throw new BridgeProtocolException("Mensagem grande demais.");

        BridgeRequest? request;
        try
        {
            request = JsonSerializer.Deserialize<BridgeRequest>(line, Json);
        }
        catch (JsonException ex)
        {
            throw new BridgeProtocolException("JSON inválido.", ex);
        }

        if (request is null || string.IsNullOrWhiteSpace(request.Id) || string.IsNullOrWhiteSpace(request.Command))
            throw new BridgeProtocolException("Pedido sem \"id\" ou \"command\".");

        return request;
    }

    public static BridgeResponse ParseResponse(string line) =>
        JsonSerializer.Deserialize<BridgeResponse>(line, Json) ?? throw new BridgeProtocolException("Resposta vazia.");

    /// <summary>Gera um token aleatório de 256 bits.</summary>
    public static string NewToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    /// <summary>Compara tokens em tempo constante (não vaza informação por tempo de resposta).</summary>
    public static bool TokenMatches(string expected, string? provided)
    {
        if (string.IsNullOrEmpty(provided)) return false;
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(provided));
    }

    /// <summary>
    /// Arquivo onde o add-in grava o token da sessão. Só o usuário logado consegue ler,
    /// então outro programa na rede (ou outro usuário da máquina) não comanda o Revit.
    /// </summary>
    public static string TokenFilePath() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BimFlow", "bridge.token");

    // ---- Leitura de argumentos com mensagens de erro claras ----

    public static string? GetString(JsonElement? args, string name) =>
        TryGet(args, name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    public static bool GetBool(JsonElement? args, string name, bool defaultValue)
    {
        if (!TryGet(args, name, out var v)) return defaultValue;
        return v.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => throw new BridgeProtocolException($"\"{name}\" deve ser true ou false."),
        };
    }

    public static IReadOnlyList<long> GetLongArray(JsonElement? args, string name)
    {
        if (!TryGet(args, name, out var v)) return [];
        if (v.ValueKind != JsonValueKind.Array) throw new BridgeProtocolException($"\"{name}\" deve ser uma lista de números.");
        return v.EnumerateArray().Select(e => e.TryGetInt64(out var n) ? n : throw new BridgeProtocolException($"\"{name}\" deve conter apenas números inteiros.")).ToList();
    }

    private static bool TryGet(JsonElement? args, string name, out JsonElement value)
    {
        value = default;
        return args is { ValueKind: JsonValueKind.Object } obj
               && obj.TryGetProperty(name, out value)
               && value.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined);
    }
}

public sealed class BridgeProtocolException : Exception
{
    public BridgeProtocolException(string message) : base(message) { }
    public BridgeProtocolException(string message, Exception inner) : base(message, inner) { }
}
