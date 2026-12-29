using LouisAgent.Core.Agent;
using LouisAgent.Core.Hosting;
using LouisAgent.Core.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Nagwag.Bench.Cli.Spotting;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Testing;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Packs.Watch.Spotting.Pretend;

namespace Nagwag.Bench.Cli.Tests.Spotting;

/// <summary>
/// The bench's own program on its committed settings, put together with a pretend spotter: the framework's real engine,
/// prompts, prices and ledger, with a scripted model for the chat. Only the Eye is left out, so nothing opens a port.
/// All it writes stands in a folder of its own, which goes with it.
/// </summary>
internal sealed class SpotterRig : IDisposable
{
    /// <summary>The profile the committed settings keep for it.</summary>
    private const string Profile = "spotter";

    private readonly string _folder = Directory.CreateTempSubdirectory("spotter-rig-").FullName;
    private readonly PretendPhotos _photos = new();
    private readonly IHost _host;
    private readonly AgentHostContext _context;

    /// <summary>Puts it together with a pretend spotter of its own.</summary>
    public SpotterRig() : this(new PretendSpotter(TimeProvider.System))
    {
    }

    /// <summary>Puts it together with this spotter, or as the program is when that is off.</summary>
    public SpotterRig(SpotterSetup? setup)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        builder.Configuration.AddInMemoryCollection(ReadCommitted());
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Agent:WorkspaceRoot"] = Directory.CreateDirectory(Path.Combine(_folder, "work")).FullName,
            ["Agent:LogDirectory"] = Logs,
            ["Agent:PricesFile"] = BenchProgram.PathOf("prices.json"),
            // Blank, so no exchange rates are fetched from the network.
            ["Agent:RatesUrl"] = "",
            ["Llm:Profiles:anthropic:Provider"] = ScriptedProvider.ProviderName
        });
        BenchComposition.AddTo(builder, _photos.Folder, _photos.Viewer, () => TextWriter.Null, picturesGoToTheAi: true,
            ChatLimits.ReadFrom(builder.Configuration), with => with.Provider(new ScriptedProvider(ChatsModel)),
            spotter: setup);

        _host = builder.Build();
        _context = _host.Services.GetRequiredService<AgentHostContext>();
        Agent = setup?.MakeAgent(() => Engines);
    }

    /// <summary>The same, and keeps the pretend spotter for the test to set.</summary>
    private SpotterRig(PretendSpotter spotter) : this(new SpotterSetup(spotter, Profile)) => Spotter = spotter;

    /// <summary>What looks at the photos, when the rig made it itself.</summary>
    public PretendSpotter Spotter { get; } = new(TimeProvider.System);

    /// <summary>The chat's own model, which none of this may ever ask.</summary>
    public ScriptedModel ChatsModel { get; } = new();

    /// <summary>The spotter's agent; none when it is off.</summary>
    public SpotterAgent? Agent { get; }

    /// <summary>Where the framework makes its agents.</summary>
    public AgentEngineFactory Engines => _context.Engines;

    /// <summary>The engine the framework keeps for the spotter, the same one its agent has.</summary>
    public AgentEngine Engine => Engines.GetOrCreate([], new SpotterIdentity().DefaultVoice, llm: Profile);

    /// <summary>The engine of the chat itself.</summary>
    public AgentEngine ChatsEngine => _context.Engine;

    /// <summary>Where the log and the ledger are.</summary>
    private string Logs => Path.Combine(_folder, "logs");

    /// <summary>What the ledger holds by now, line by line.</summary>
    public IReadOnlyList<string> ReadLedger()
    {
        var file = Directory.GetFiles(Logs, "usage-*.jsonl", SearchOption.AllDirectories).SingleOrDefault();
        if (file is null) return [];

        using var reader = new StreamReader(new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
        return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _host.Dispose();
        _photos.Dispose();
        // Lets go of the run's log file, so its folder can go too.
        AgentLogging.Configure(null);
        Directory.Delete(_folder, recursive: true);
    }

    /// <summary>The committed settings without the Eye's server, whose tools the framework would ask it for.</summary>
    private static IEnumerable<KeyValuePair<string, string?>> ReadCommitted() =>
        new ConfigurationBuilder().AddJsonFile(BenchProgram.PathOf("appsettings.json")).Build().AsEnumerable()
            .Where(setting => setting.Value is not null &&
                              !setting.Key.StartsWith("McpServers:Servers", StringComparison.Ordinal));
}
