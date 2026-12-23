using LouisAgent.Cli;
using LouisAgent.Core.Hosting.Builder;
using Microsoft.Extensions.Hosting;
using Nagwag.Bench.Cli;

// Usage: dotnet run [-- "one question"], from this folder, which holds the settings. With no question it opens a chat.
// The builder gets no arguments: they are what the person asks, never the program's settings.
var builder = Host.CreateApplicationBuilder();
builder.AddLouisAgent(BenchComposition.Compose);
await builder.Build().RunCliAsync(args, BenchComposition.Toolsets);
