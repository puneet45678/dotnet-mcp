using DotnetMcp.Host;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var pluginsRoot = ResolvePluginsRoot();

if (pluginsRoot is null)
{
    Console.Error.WriteLine("[dotnet-mcp] Could not locate a 'plugins' directory. " +
        "Set DOTNET_MCP_PLUGINS_DIR to its path.");
    return;
}

var builder = Host.CreateApplicationBuilder(args);

builder.Logging.ClearProviders();

var mcpBuilder = builder.Services
    .AddMcpServer()
    .WithStdioServerTransport();

foreach (var assembly in PluginLoader.LoadFromDirectory(pluginsRoot))
    mcpBuilder.WithToolsFromAssembly(assembly);

await builder.Build().RunAsync();

static string? ResolvePluginsRoot()
{
    // 1. Explicit override via environment variable
    var env = Environment.GetEnvironmentVariable("DOTNET_MCP_PLUGINS_DIR");
    if (!string.IsNullOrWhiteSpace(env) && Directory.Exists(env))
        return Path.GetFullPath(env);

    // 2. Walk up from the binary location (works for the installed tool and for repo builds)
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir is not null)
    {
        var candidate = Path.Combine(dir.FullName, "plugins");
        if (Directory.Exists(candidate))
            return candidate;
        dir = dir.Parent;
    }

    // The working directory is deliberately not searched: MCP clients start the server inside
    // the user's project, and a "plugins" folder there must not replace ours or be loaded as code.
    return null;
}
