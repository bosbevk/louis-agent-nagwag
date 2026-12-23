using LouisAgent.Core.Config.Settings;
using LouisAgent.Core.Mcp;
using Microsoft.Extensions.Configuration;

namespace Nagwag.Bench.Cli.Tests;

/// <summary>What the composition says of the settings before anything is started on them.</summary>
public sealed class BenchCompositionTests
{
    /// <summary>Where the committed settings' one model takes its key from.</summary>
    private const string ModelKey = "Llm:Profiles:anthropic:ApiKey";

    /// <summary>A key that is missing or blank can't ask a model, and any other counts as one.</summary>
    /// <param name="key">What stands in for a person's key, or nothing when the setting isn't there at all.</param>
    /// <param name="isThere">Whether there is a key to ask a model with.</param>
    [TestCase(null, false, TestName = "AMissingKey_IsNoKey")]
    [TestCase("  ", false, TestName = "ABlankKey_IsNoKey")]
    [TestCase("not-a-real-key", true, TestName = "AKeyThatIsSet_IsAKey")]
    public void TheModelKey_IsThere_OnlyOnceItIsSet(string? key, bool isThere)
    {
        var settings = new ConfigurationBuilder()
            .AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json"))
            .AddInMemoryCollection(key is null ? [] : new Dictionary<string, string?> { [ModelKey] = key })
            .Build();

        Assert.Multiple(() =>
        {
            Assert.That(BenchComposition.HasModelKey(settings), Is.EqualTo(isThere));
            // The framework, which hands the key to the model, reads the same settings the same way.
            Assert.That(CoreSettingsBinding.From(settings).Llm.HostProfile().ApiKey is not null, Is.EqualTo(isThere));
        });
    }

    /// <summary>
    /// The Eye is read where the framework calls its tools, so what the program says of an Eye is said of the one that
    /// gets the orders, on the committed address and on another alike.
    /// </summary>
    [Test]
    public void TheEyesAddress_IsTheOneTheFrameworkCallsItAt()
    {
        var committed = new ConfigurationBuilder()
            .AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json"))
            .Build();
        var moved = new ConfigurationBuilder()
            .AddConfiguration(committed)
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["McpServers:Servers:eye:Address"] = "http://127.0.0.1:6200/mcp"
            })
            .Build();

        Assert.Multiple(() =>
        {
            Assert.That(BenchComposition.EyeAddress(committed), Is.EqualTo(FrameworksAddress(committed)));
            Assert.That(BenchComposition.EyeAddress(moved), Is.EqualTo(new Uri("http://127.0.0.1:6200/mcp")));
            Assert.That(FrameworksAddress(moved), Is.EqualTo(new Uri("http://127.0.0.1:6200/mcp")));
        });
    }

    /// <summary>The Eye's address as the framework binds it, under the name its toolset is asked for by.</summary>
    private static Uri FrameworksAddress(IConfiguration settings)
    {
        var servers = settings.GetSection(McpServersOptions.Section).Get<McpServersOptions>()!;
        return new Uri(servers.Servers[BenchComposition.Toolsets.Single()].Address!);
    }
}
