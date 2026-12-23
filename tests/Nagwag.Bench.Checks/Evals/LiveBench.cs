using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Agent;
using LouisAgent.Core.Hosting;
using LouisAgent.Core.Hosting.Builder;
using LouisAgent.Core.Llm.Providers;
using LouisAgent.Core.Logging;
using LouisAgent.Core.Mcp;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Nagwag.Bench.Checks.Evals.Stops;
using Nagwag.Bench.Checks.Messages;
using Nagwag.Bench.Checks.Messages.Holes;
using Nagwag.Bench.Cli;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Opening;
using Nagwag.Bench.Testing;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;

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
    /// The parts no Eye calls pretend, since the device service has no driver, real or pretend, for them yet.
    /// </summary>
    private static readonly DevicePart[] NoDriverYet =
        [DevicePart.ServoSupply, DevicePart.CoreSupply, DevicePart.Sonar, DevicePart.Microphones];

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
    /// Makes the agent, hands it over with its host's context, and lets it go again. It throws when what answers at the
    /// Eye's address isn't all pretend, when the agent can't use its tools, and when this stop comes before the end.
    /// </summary>
    public async Task RunAsync(PretendEye eye, Func<AgentEngine, AgentHostContext, CancellationToken, Task> run,
        CancellationToken stopping = default)
    {
        // Before there is an agent at all, so nothing real can be ordered by one.
        var health = (await EyeHealthReader.ReadAsync(eye.Address)).Health;
        if (health is null || !IsAllPretend(health)) throw new NotPretendException(eye.Address);

        // No agent is made for a run that was stopped while its Eye started.
        stopping.ThrowIfCancellationRequested();

        var workspace = Directory.CreateTempSubdirectory("nagwag-evals-").FullName;
        var ended = false;
        try
        {
            await Build(workspace, eye).RunAgentAsync(async (context, hostStopping) =>
            {
                using var ending = CancellationTokenSource.CreateLinkedTokenSource(stopping, hostStopping);
                await run(context.Engines.GetOrCreate(BenchComposition.Toolsets), context, ending.Token);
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
    /// spending limit and the cost in rand need, and the address of this Eye in place of any other.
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

    /// <summary>
    /// Whether nothing real is behind this Eye. It must say of every part it could have that it is pretend, or of one
    /// with no driver yet that nobody watches it; a part the device gains later counts as real until it says so too.
    /// </summary>
    private static bool IsAllPretend(HealthReply health) => Enum.GetValues<DevicePart>().All(part => part switch
    {
        _ when health.PretendParts.Contains(part) => true,
        // The service's own memory for its pictures, the same on every Eye, with no hardware behind it.
        DevicePart.FrameStore => true,
        _ => NoDriverYet.Contains(part) && !IsAnswered(health, part)
    });

    /// <summary>
    /// Whether something answers for this part, well or badly. Of one with nothing behind it an Eye says that it isn't
    /// fitted or watched, or it says nothing.
    /// </summary>
    private static bool IsAnswered(HealthReply health, DevicePart part) => health.Parts.Any(known =>
        known.Part == part && known.Condition is not (PartCondition.NotFitted or PartCondition.NotMonitored));
}
