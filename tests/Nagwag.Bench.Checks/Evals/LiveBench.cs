using LouisAgent.Core.Hosting;
using LouisAgent.Core.Hosting.Builder;
using LouisAgent.Core.Llm.Providers;
using LouisAgent.Core.Logging;
using LouisAgent.Core.Mcp;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Nagwag.Bench.Checks.Pretend;
using Nagwag.Bench.Cli;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Photos;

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
    /// <summary>
    /// Whether the agent is made without a person's key, for a replay, which asks no model. A request that went out all
    /// the same would then be refused, and cost nothing.
    /// </summary>
    public bool WithoutKey { get; init; }

    /// <summary>
    /// Makes the agent, hands over a player to talk to it with its host's context, and lets it go again. It throws when
    /// what answers at the Eye's address isn't all pretend, at the start or when the player is about to say yes, when
    /// the agent can't use its tools, and when this stop comes before the end.
    /// </summary>
    /// <param name="eye">The pretend Eye it talks to.</param>
    /// <param name="run">What the player does.</param>
    /// <param name="picturesGoToTheAi">
    /// Whether this one run may have a picture read by the model. Only the caller says so: the person's own setting is
    /// never read here.
    /// </param>
    /// <param name="stopping">What stops it before its end.</param>
    public async Task RunAsync(PretendEye eye, Func<EvalPlayer, AgentHostContext, CancellationToken, Task> run,
        bool picturesGoToTheAi = false, CancellationToken stopping = default)
    {
        // Before there is an agent at all, so nothing real can be ordered by one.
        var builder = EvalsSettings.CreateBuilder(out var limits);
        await PretendCheck.RequireAsync(eye.Address, limits.Health);

        // No agent is made for a run that was stopped while its Eye started.
        stopping.ThrowIfCancellationRequested();

        // The model may ask for a photo as well, and then no window opens on the person who started the run.
        using var photos = new PretendPhotos();
        var workspace = Directory.CreateTempSubdirectory("nagwag-evals-").FullName;
        var ended = false;
        try
        {
            var host = Build(builder, workspace, eye, photos, picturesGoToTheAi, limits);
            await host.RunAgentAsync(async (context, hostStopping) =>
            {
                using var ending = CancellationTokenSource.CreateLinkedTokenSource(stopping, hostStopping);
                var engine = context.Engines.GetOrCreate(BenchComposition.Toolsets);
                // Another Eye can take the address after the check above, so the player asks again before each yes.
                var player = new EvalPlayer(engine, eye, photos.Viewer,
                    () => PretendCheck.RequireAsync(eye.Address, limits.Health));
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
    /// The host, on the settings every paid model runs on but for these: an empty folder to work in, the address of
    /// this Eye in place of any other, and short waits for one that never answers a turn. Its photos go where they are
    /// told to here.
    /// </summary>
    private IHost Build(HostApplicationBuilder builder, string workspace, PretendEye eye, PretendPhotos photos,
        bool picturesGoToTheAi, ChatLimits limits)
    {
        var forAPlay = new Dictionary<string, string?>
        {
            ["Agent:WorkspaceRoot"] = workspace,
            [McpServersOptions.KeyOf(BenchComposition.Eye, nameof(McpServerOptions.Address))] = eye.Address.ToString()
        };
        builder.Configuration.AddInMemoryCollection(forAPlay);
        // A stand-in is in this process, whatever address its profile holds. A real model is held to the setting.
        if (standIn is not null) builder.Configuration[PictureConsent.StayHere] = "false";
        if (WithoutKey) builder.Configuration.AddInMemoryCollection(EvalsSettings.WithoutKeys(builder.Configuration));
        // Any other Eye is waited for as long as the terminal waits, so what is measured is what a person gets.
        if (eye.Scene == EyeScene.AnswerLost) builder.Configuration.AddInMemoryCollection(ShortWaits.Settings);

        // Whether a picture is read is the run's to say, whatever the person's own settings hold, so a run costs what
        // it was priced at. No person sits at these chats, so what the program would tell one goes nowhere.
        var nowhere = TextWriter.Null;
        BenchComposition.AddTo(builder, photos.Folder, photos.Viewer, () => nowhere, picturesGoToTheAi, limits,
            agent =>
        {
            if (standIn is not null) agent.Provider(standIn);
        }, isMeasured: true);
        return builder.Build();
    }
}
