using LouisAgent.Core.Config.Settings;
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
}
