using LouisAgent.Abstractions.Logging.Content;
using LouisAgent.Choices;
using LouisAgent.Core.Config.Choices;
using LouisAgent.Core.Config.Settings;
using LouisAgent.Core.Config.ToolSearch;
using LouisAgent.Core.Logging;
using LouisAgent.Core.Mcp;
using LouisAgent.Core.Pricing.Prices;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests;

/// <summary>
/// The files the program is committed with: one Eye on this machine, the tools the agent may have, a priced model, and
/// nothing secret.
/// </summary>
public sealed class BenchSettingsTests
{
    /// <summary>The program's own folder, which it is started in.</summary>
    private const string Folder = "src/Nagwag.Bench.Cli";

    /// <summary>The one server the settings name.</summary>
    private const string Eye = "eye";

    /// <summary>The words in a key's name that mark its value as a secret, or as a person's own yes.</summary>
    internal static readonly string[] NeverCommitted = ["Key", "Hash", "Token", "Secret", "Password"];

    /// <summary>The Eye's tools the agent goes without, each with why.</summary>
    private static readonly Dictionary<DeviceTool, string> LeftOut = new()
    {
        [DeviceTool.CameraCaptureAdjusted] = "our own photo tools are to ask for it, never the agent straight",
        [DeviceTool.CameraWatch] = "the watch in our own code is to ask for it, never the agent straight",
        [DeviceTool.InfraredSetIllumination] = "the Eye's lights are to change, and their new tool joins then"
    };

    /// <summary>The settings as committed, read from the file alone, never from this machine.</summary>
    private static readonly IConfigurationRoot Settings =
        new ConfigurationBuilder().AddJsonFile(PathOf("appsettings.json")).Build();

    /// <summary>One server is named, the Eye on this machine, and its word about its own tools is trusted.</summary>
    [Test]
    public void TheEye_IsTheOneServer_OnThisMachine()
    {
        var servers = ReadServers();

        Assert.That(servers.Keys, Is.EqualTo(new[] { Eye }));
        Assert.Multiple(() =>
        {
            Assert.That(new Uri(servers[Eye].Address!).IsLoopback, Is.True);
            Assert.That(servers[Eye].Trusted, Is.True);
            Assert.That(servers[Eye].ReadsLinks, Is.False);
        });
    }

    /// <summary>
    /// Every tool a device can offer is one the agent may have, on every Eye or on one with motors, or is left out with
    /// a reason.
    /// </summary>
    [Test]
    public void EveryDeviceTool_IsAllowed_OrLeftOutWithAReason()
    {
        var allowed = EyeTools.FindNames(Settings, hasNoMotors: false);

        var expected = Enum.GetValues<DeviceTool>().Where(tool => !LeftOut.ContainsKey(tool))
            .Select(tool => tool.Wire());

        Assert.That(allowed, Is.EquivalentTo(expected),
            $"""
            Put the new tool in {Folder}/appsettings.json, under {EyeTools.EveryEyesSetting} when every Eye has it or
            {EyeTools.TurningSetting} when only one with motors does, or on this test's left-out list with a reason, in
            the change that adds it.
            """);
    }

    /// <summary>No key, token or accepted hash is committed: each belongs in a person's own secrets.</summary>
    [Test]
    public void NoSecret_IsCommitted()
    {
        var keys = Settings.AsEnumerable().Select(setting => setting.Key).ToList();

        var secrets = keys.Where(key =>
            NeverCommitted.Any(word => key.EndsWith(word, StringComparison.OrdinalIgnoreCase)));

        Assert.Multiple(() =>
        {
            Assert.That(keys, Is.Not.Empty);
            Assert.That(secrets, Is.Empty);
        });
    }

    /// <summary>The model has a short name, thinks at the effort chosen for the bench, and has a price.</summary>
    [Test]
    public void TheModel_IsNamed_AndPriced()
    {
        var core = CoreSettingsBinding.From(Settings);
        var model = core.Llm.HostProfile();

        var price = PriceTable.Load(PathOf(core.Agent.PricesFile ?? "")).Find(model.Model);

        Assert.Multiple(() =>
        {
            Assert.That(model.Alias, Is.EqualTo("haiku"));
            Assert.That(model.Thinking, Is.EqualTo(ThinkingEffort.Medium));
            Assert.That(price?.Input, Is.EqualTo(0.10m));
            Assert.That(price?.Output, Is.EqualTo(0.50m));
        });
    }

    /// <summary>
    /// The agent sees every tool it may have, never behind a search, and a log line shows a hash of what was said.
    /// </summary>
    [Test]
    public void TheAgent_HidesNoTool_AndLogsNoWords()
    {
        var agent = CoreSettingsBinding.From(Settings).Agent;

        Assert.Multiple(() =>
        {
            Assert.That(agent.ToolSearch, Is.EqualTo(ToolSearchMode.Off));
            Assert.That(Settings["Agent:LogContent"], Is.EqualTo("hashed"));
            Assert.That(agent.LogContent, Is.EqualTo(LogContentMode.Hashed));
        });
    }

    /// <summary>
    /// The screen is the chat's, so only warnings and errors of the log reach it, and all of the log is kept in files.
    /// </summary>
    [Test]
    public void TheLog_LeavesTheScreenToTheChat_AndIsKept()
    {
        var agent = CoreSettingsBinding.From(Settings).Agent;

        Assert.Multiple(() =>
        {
            Assert.That(agent.ConsoleLog, Is.EqualTo(ConsoleLogMode.Warnings));
            Assert.That(agent.LogDirectory, Is.EqualTo("../../logs"));
        });
    }

    /// <summary>
    /// The one variable the launch profile sets is the environment's name, which lets a developer's own secrets in.
    /// </summary>
    [Test]
    public void TheLaunchProfile_SetsNoVariable_ButTheEnvironment()
    {
        var launch = new ConfigurationBuilder()
            .AddJsonFile(PathOf("Properties/launchSettings.json"), optional: true).Build();

        var variables = launch.GetSection("profiles").GetChildren()
            .SelectMany(profile => profile.GetSection("environmentVariables").GetChildren())
            .Select(variable => $"{variable.Key}={variable.Value}");

        Assert.That(variables, Is.EqualTo(new[] { "DOTNET_ENVIRONMENT=Development" }));
    }

    /// <summary>The servers the settings name, bound as the framework binds them.</summary>
    private static Dictionary<string, McpServerOptions> ReadServers() =>
        Settings.GetSection(McpServersOptions.Section).Get<McpServersOptions>()?.Servers ?? [];

    /// <summary>The full path of one of the program's own files.</summary>
    private static string PathOf(string file) => RepositoryFolder.PathOf(Path.Combine(Folder, file));
}
