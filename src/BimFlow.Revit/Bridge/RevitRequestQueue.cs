using System.Collections.Concurrent;
using Autodesk.Revit.UI;
using BimFlow.Core.Bridge;

namespace BimFlow.Revit.Bridge;

/// <summary>
/// A API do Revit só pode ser usada na thread principal do Revit.
/// Os pedidos chegam pela rede em outra thread, entram nesta fila, e um <see cref="ExternalEvent"/>
/// pede ao Revit para executá-los quando ele estiver livre.
/// </summary>
internal sealed class RevitRequestQueue : IExternalEventHandler
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    private readonly ConcurrentQueue<Pending> _queue = new();
    private readonly Func<UIApplication, BridgeRequest, BridgeResponse> _handler;
    private ExternalEvent? _event;

    public RevitRequestQueue(Func<UIApplication, BridgeRequest, BridgeResponse> handler) => _handler = handler;

    /// <summary>Precisa ser chamado na thread do Revit (no OnStartup).</summary>
    public void Initialize() => _event ??= ExternalEvent.Create(this);

    public async Task<BridgeResponse> EnqueueAsync(BridgeRequest request, CancellationToken ct)
    {
        if (_event is null) return BridgeResponse.Failure(request.Id, "Ponte não inicializada.");

        var pending = new Pending(request, new TaskCompletionSource<BridgeResponse>(TaskCreationOptions.RunContinuationsAsynchronously));
        _queue.Enqueue(pending);

        var raised = _event.Raise();
        if (raised is ExternalEventRequest.Denied or ExternalEventRequest.TimedOut)
            return BridgeResponse.Failure(request.Id, "O Revit recusou o pedido. Feche janelas abertas no Revit e tente de novo.");

        try
        {
            return await pending.Completion.Task.WaitAsync(Timeout, ct).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            return BridgeResponse.Failure(request.Id,
                "O Revit não respondeu a tempo. Ele pode estar ocupado ou com uma janela aberta esperando o usuário.");
        }
    }

    /// <summary>Executado pelo Revit, na thread principal.</summary>
    public void Execute(UIApplication app)
    {
        while (_queue.TryDequeue(out var pending))
        {
            try
            {
                pending.Completion.TrySetResult(_handler(app, pending.Request));
            }
            catch (Exception ex)
            {
                pending.Completion.TrySetResult(BridgeResponse.Failure(pending.Request.Id, ex.Message));
            }
        }
    }

    public string GetName() => "BimFlow - Agente de IA";

    public void Dispose()
    {
        while (_queue.TryDequeue(out var pending))
            pending.Completion.TrySetResult(BridgeResponse.Failure(pending.Request.Id, "Revit encerrando."));
        _event?.Dispose();
        _event = null;
    }

    private sealed record Pending(BridgeRequest Request, TaskCompletionSource<BridgeResponse> Completion);
}
