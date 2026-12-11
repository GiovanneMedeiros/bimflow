using BimFlow.Core.Bridge;
using BimFlow.Mcp;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = Host.CreateApplicationBuilder(args);

// No MCP via stdio, o stdout é o canal do protocolo: todo log precisa ir para o stderr.
builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);

var port = int.TryParse(Environment.GetEnvironmentVariable("BIMFLOW_PORT"), out var p) ? p : BridgeProtocol.DefaultPort;
builder.Services.AddSingleton(new BridgeClient(port));

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly();

await builder.Build().RunAsync();
