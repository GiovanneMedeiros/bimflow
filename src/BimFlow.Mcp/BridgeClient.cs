using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using BimFlow.Core.Bridge;

namespace BimFlow.Mcp;

/// <summary>Cliente da ponte local do add-in. Uma conexão curta por pedido: simples e robusto.</summary>
public sealed class BridgeClient(int port)
{
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan ResponseTimeout = TimeSpan.FromSeconds(90);
    private static readonly JsonSerializerOptions Pretty = new(BridgeProtocol.Json) { WriteIndented = true };

    public int Port { get; } = port;

    /// <summary>
    /// Envia um comando e devolve o resultado como JSON formatado (é o que o modelo de IA lê).
    /// Erros viram texto explicativo em vez de exceção, para o agente conseguir orientar o usuário.
    /// </summary>
    public async Task<string> CallAsync(string command, object? args, CancellationToken ct)
    {
        var token = ReadToken();
        if (token is null)
            return NotRunningMessage;

        var request = new BridgeRequest(
            Guid.NewGuid().ToString("N"),
            token,
            command,
            args is null ? null : JsonSerializer.SerializeToElement(args, BridgeProtocol.Json));

        try
        {
            using var client = new TcpClient();
            using (var connectCts = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                connectCts.CancelAfter(ConnectTimeout);
                await client.ConnectAsync("127.0.0.1", Port, connectCts.Token);
            }

            var stream = client.GetStream();
            await using var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
            using var reader = new StreamReader(stream, Encoding.UTF8);

            await writer.WriteLineAsync(BridgeProtocol.Serialize(request).AsMemory(), ct);

            using var responseCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            responseCts.CancelAfter(ResponseTimeout);
            var line = await reader.ReadLineAsync(responseCts.Token)
                       ?? throw new IOException("A conexão foi fechada sem resposta.");

            var response = BridgeProtocol.ParseResponse(line);
            if (!response.Ok) return $"Erro do Revit: {response.Error}";

            return response.Result is { } result ? JsonSerializer.Serialize(result, Pretty) : "{}";
        }
        catch (SocketException)
        {
            return NotRunningMessage;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return "O Revit demorou demais para responder. Verifique se não há uma janela aberta esperando o usuário.";
        }
        catch (Exception ex) when (ex is IOException or JsonException or BridgeProtocolException)
        {
            return $"Falha na comunicação com o Revit: {ex.Message}";
        }
    }

    private const string NotRunningMessage =
        "Não consegui falar com o Revit. Peça ao usuário para abrir o Revit com um projeto e clicar em BimFlow > Agente IA para ligar a ponte.";

    private static string? ReadToken()
    {
        var path = BridgeProtocol.TokenFilePath();
        try
        {
            return File.Exists(path) ? File.ReadAllText(path).Trim() : null;
        }
        catch (IOException)
        {
            return null;
        }
    }
}
