using System.Net;
using System.Net.Sockets;
using System.Text;
using BimFlow.Core.Bridge;

namespace BimFlow.Revit.Bridge;

/// <summary>
/// Servidor TCP local (127.0.0.1) que recebe pedidos do servidor MCP.
/// <list type="bullet">
/// <item>Só aceita conexões da própria máquina.</item>
/// <item>Cada pedido precisa do token da sessão, gravado num arquivo que só o usuário lê.</item>
/// <item>Fica desligado até o usuário clicar em "Agente IA".</item>
/// </list>
/// </summary>
internal sealed class BridgeServer : IDisposable
{
    private readonly RevitRequestQueue _queue;
    private TcpListener? _listener;
    private CancellationTokenSource? _cts;
    private string _token = string.Empty;

    public BridgeServer(RevitRequestQueue queue, int port = BridgeProtocol.DefaultPort)
    {
        _queue = queue;
        Port = port;
    }

    public int Port { get; }
    public bool IsRunning => _listener is not null;

    public void Start()
    {
        if (IsRunning) return;

        _token = BridgeProtocol.NewToken();
        var tokenFile = BridgeProtocol.TokenFilePath();
        Directory.CreateDirectory(Path.GetDirectoryName(tokenFile)!);
        File.WriteAllText(tokenFile, _token);

        _cts = new CancellationTokenSource();
        _listener = new TcpListener(IPAddress.Loopback, Port);
        try
        {
            _listener.Start();
        }
        catch (SocketException ex)
        {
            _listener = null;
            throw new InvalidOperationException($"A porta {Port} já está em uso. Outro Revit com o BimFlow pode estar aberto.", ex);
        }

        _ = AcceptLoopAsync(_listener, _cts.Token);
    }

    public void Stop()
    {
        _cts?.Cancel();
        _listener?.Stop();
        _listener = null;
        _cts?.Dispose();
        _cts = null;

        try { File.Delete(BridgeProtocol.TokenFilePath()); } catch (IOException) { /* sem problema */ }
    }

    public void Dispose() => Stop();

    private async Task AcceptLoopAsync(TcpListener listener, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            TcpClient client;
            try
            {
                client = await listener.AcceptTcpClientAsync(ct).ConfigureAwait(false);
            }
            catch (Exception) when (ct.IsCancellationRequested)
            {
                return;
            }
            catch (SocketException)
            {
                continue;
            }

            _ = HandleClientAsync(client, ct);
        }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken ct)
    {
        using (client)
        {
            try
            {
                var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.UTF8);
                await using var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };

                while (!ct.IsCancellationRequested && await reader.ReadLineAsync(ct).ConfigureAwait(false) is { } line)
                {
                    if (line.Length == 0) continue;
                    var response = await ProcessAsync(line, ct).ConfigureAwait(false);
                    await writer.WriteLineAsync(BridgeProtocol.Serialize(response).AsMemory(), ct).ConfigureAwait(false);
                }
            }
            catch (Exception) when (ct.IsCancellationRequested) { }
            catch (IOException) { /* cliente desconectou */ }
        }
    }

    private async Task<BridgeResponse> ProcessAsync(string line, CancellationToken ct)
    {
        BridgeRequest request;
        try
        {
            request = BridgeProtocol.ParseRequest(line);
        }
        catch (BridgeProtocolException ex)
        {
            return BridgeResponse.Failure("?", ex.Message);
        }

        if (!BridgeProtocol.TokenMatches(_token, request.Token))
            return BridgeResponse.Failure(request.Id, "Token inválido. Religue o agente no Revit.");

        if (!BridgeCommands.All.Contains(request.Command))
            return BridgeResponse.Failure(request.Id, $"Comando desconhecido: {request.Command}");

        if (request.Command == BridgeCommands.Ping)
            return BridgeResponse.Success(request.Id, new { pong = true });

        return await _queue.EnqueueAsync(request, ct).ConfigureAwait(false);
    }
}
