using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Hosting;
using LouisAgent.Core.Hosting.Builder;
using LouisAgent.Core.Llm.Providers;
using LouisAgent.Core.Logging;
using LouisAgent.Core.Mcp;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Nagwag.Bench.Checks.Messages;
using Nagwag.Bench.Checks.Messages.Holes;
using Nagwag.Bench.Checks.Pretend;
using Nagwag.Bench.Cli;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Testing;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Eye;

namespace Nagwag.Bench.Checks.Evals;

/// <summary>
/// The bench's own agent with the real model, made as the command line makes it: its settings, a person's key and the
/// tools they accepted. It only ever orders the pretend Eye it is handed.
/// </summary>
/// <param name="standIn">
/// One more provider, which the settings may name to have a test play the model. A real run gives none.
/// </param>
public sealed class LiveBench(ILlmProvider? standIn = null)
{
    /// <summary>The setting that says where the logs go.</summary>
    private const string LogDirectory = "Agent:LogDirectory";

    /// <summary>The setting that says where the prices are.</summary>
    private const string PricesFile = "Agent:PricesFile";

    /// <summary>
    /// The folder a run is kept in, with its logs: the evals' own, in the command line's logs folder.
    /// </summary>
    public string Folder
    {
        get
        {
            using var settings = CreateBuilder().Configuration;
            return PathFrom(settings, LogDirectory, "evals");
        }
    }

    /// <summary>
    /// The command line's own host builder, wherever this program was started: its folder holds the settings and its
    /// name finds the user secrets, which .NET reads only in Development.
    /// </summary>
    public static HostApplicationBuilder CreateBuilder()
    {
        var asTheCommandLine = new HostApplicationBuilderSettings
        {
            ApplicationName = typeof(BenchComposition).Assembly.GetName().Name,
            ContentRootPath = BenchProgram.Folder,
            EnvironmentName = Environments.Development
        };
        return Host.CreateApplicationBuilder(asTheCommandLine);
    }

    /// <summary>
    /// What a run can't start without, in words that say how to fix it; none when nothing is missing.
    /// </summary>
    public string? FindWhatIsMissing()
    {
        using var settings = CreateBuilder().Configuration;
        if (!BenchComposition.HasModel(settings)) return MessageText.Format(BenchUserText.NoModelChosen);
        if (BenchComposition.FindMissingKey(settings) is not { } setting) return null;

        var noKey = new NoKeyHoles(setting);
        return MessageText.Format(ChecksUserText.NoKey, noKey);
    }

    /// <summary>
    /// Makes the agent, hands over a player to talk to it with its host's context, and lets it go again. It throws when
    /// what answers at the Eye's address isn't all pretend, at the start or when the player is about to say yes, when
    /// the agent can't use its tools, and when this stop comes before the end.
    /// </summary>
    public async Task RunAsync(PretendEye eye, Func<EvalPlayer, AgentHostContext, CancellationToken, Task> run,
        CancellationToken stopping = default)
    {
        // Before there is an agent at all, so nothing real can be ordered by one.
        await PretendCheck.RequireAsync(eye.Address);

        // No agent is made for a run that was stopped while its Eye started.
        stopping.ThrowIfCancellationRequested();

        var workspace = Directory.CreateTempSubdirectory("nagwag-evals-").FullName;
        var ended = false;
        try
        {
            await Build(workspace, eye).RunAgentAsync(async (context, hostStopping) =>
            {
                using var ending = CancellationTokenSource.CreateLinkedTokenSource(stopping, hostStopping);
                var engine = context.Engines.GetOrCreate(BenchComposition.Toolsets);
                // Another Eye can take the address after the check above, so the player asks again before each yes.
                var player = new EvalPlayer(engine, eye, () => PretendCheck.RequireAsync(eye.Address));
                await run(player, context, ending.Token);
                ended = true;
            });
        }
        finally
        {
            // Lets go of this host's log file, which the next one would go on writing to.
            AgentLogging.Configure(null);
            Directory.Delete(workspace, recursive: true);
        }

        // The framework ends a host that a person stopped as if all went well, so it is said here.
        if (!ended) throw new OperationCanceledException();
    }

    /// <summary>
    /// The host, on a person's own settings but for these: an empty folder to work in, the evals' own logs, what the
    /// spending limit and the cost in rand need, the address of this Eye in place of any other, and short waits for one
    /// that never answers a turn.
    /// </summary>
    private IHost Build(string workspace, PretendEye eye)
    {
        var builder = CreateBuilder();
        var forARun = new Dictionary<string, string?>
        {
            ["Agent:WorkspaceRoot"] = workspace,
            [LogDirectory] = PathFrom(builder.Configuration, LogDirectory, "evals"),
            [PricesFile] = PathFrom(builder.Configuration, PricesFile),
            ["Agent:UsageLedger"] = "true",
            ["Agent:DisplayCurrency"] = "ZAR",
            [McpServersOptions.KeyOf(BenchComposition.Toolsets.Single(), nameof(McpServerOptions.Address))] =
                eye.Address.ToString()
        };
        builder.Configuration.AddInMemoryCollection(forARun);
        // Any other Eye is waited for as long as the terminal waits, so what is measured is what a person gets.
        if (eye.Scene == EyeScene.AnswerLost) builder.Configuration.AddInMemoryCollection(ShortWaits.Settings);

        builder.AddLouisAgent(agent =>
        {
            BenchComposition.Compose(agent);
            if (standIn is not null) agent.Provider(standIn);
        });
        return builder.Build();
    }

    /// <summary>The path this setting holds, seen from the command line's own folder, and this beneath it.</summary>
    private static string PathFrom(IConfiguration settings, string name, string beneath = "") =>
        Path.GetFullPath(Path.Combine(settings[name] ?? "", beneath), BenchProgram.Folder);
}
