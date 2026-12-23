using LouisAgent.Abstractions.Messages;
using LouisAgent.Cli;
using LouisAgent.Core.Agent.Toolsets;
using LouisAgent.Core.Hosting.Builder;
using LouisAgent.Core.Hosting.Builder.ProgramFiles;
using Microsoft.Extensions.Hosting;
using Nagwag.Bench.Cli;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes;
using Nagwag.Bench.Cli.Opening;

// Usage: dotnet run [-- "one question"], from this folder, which holds the settings. With no question it opens a chat.
// The builder gets no arguments: they are what the person asks, never the program's settings.
var builder = Host.CreateApplicationBuilder();
if (FindWhatIsMissing(builder) is { } missing) return Stop(missing);

try
{
    builder.AddLouisAgent(BenchComposition.Compose);
    // Which Eye this is, shown to the person before the first question. The agent never sees it.
    var opening = await EyeHealthReader.ReadOpeningAsync(BenchComposition.EyeAddress(builder.Configuration));
    await builder.Build().RunCliAsync(args, BenchComposition.Toolsets, opening);
    return 0;
}
// The Eye doesn't answer, or its tools aren't the ones a person accepted. Any other failure is left to show itself.
catch (ToolsetException refused)
{
    var notReady = new EyeNotReadyHoles(refused.Message);
    return Stop(MessageText.Format(BenchUserText.EyeNotReady, notReady));
}

// What the program can't start without: its settings file first, since without it every setting is missing.
static string? FindWhatIsMissing(HostApplicationBuilder builder)
{
    try
    {
        AppSettingsFile.Require(builder.Environment);
    }
    catch (InvalidOperationException noFile)
    {
        return noFile.Message;
    }

    return BenchComposition.HasModelKey(builder.Configuration) ? null : MessageText.Format(BenchUserText.NoModelKey);
}

// Tells the person why there is no chat, a line apart from the log, and gives the exit code of a run that failed.
static int Stop(string why)
{
    Console.Error.WriteLine();
    Console.Error.WriteLine(why);
    return 1;
}
