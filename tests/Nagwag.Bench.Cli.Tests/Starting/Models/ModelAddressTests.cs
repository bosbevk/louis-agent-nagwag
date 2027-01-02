using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Starting.Models;

/// <summary>
/// Which address a model may be asked at: a whole one with no user in it, and with a key only over https or on this
/// computer. A start that stops names the setting and never what stands in it.
/// </summary>
public sealed class ModelAddressTests
{
    private const string Endpoint = "Llm:Profiles:anthropic:Endpoint";

    private const string NeedsHttps = $"{Endpoint} has to start with https://";

    private const string Unread = $"{Endpoint} can't be read";

    /// <summary>A key goes over https, or to this computer. One that is needed counts as one that is set.</summary>
    [TestCase("anthropic", "http://models.invalid", "a-key", NeedsHttps)]
    [TestCase("anthropic", "http://models.invalid", "", NeedsHttps)]
    [TestCase("ollama", "http://ollama.com", "", NeedsHttps)]
    [TestCase("ollama", "http://192.0.2.20:11434", "a-key", NeedsHttps)]
    [TestCase("openai-compatible", "http://models.invalid/v1", "a-key", NeedsHttps)]
    [TestCase("openai-compatible", "HTTP://models.invalid/v1", "a-key", NeedsHttps)]
    [TestCase("anthropic", "https://models.invalid", "a-key", null)]
    [TestCase("anthropic", "http://127.0.0.1:8080", "a-key", null)]
    [TestCase("openai-compatible", "http://localhost.:8080/v1", "a-key", null)]
    [TestCase("anthropic", "", "a-key", null)]
    public void AKey_GoesOverHttps_OrToThisComputer(string provider, string address, string key, string? says) =>
        Hold(provider, address, key, says);

    /// <summary>A model on another computer at home that wants no key may be asked over http.</summary>
    [TestCase("ollama", "http://192.0.2.20:11434")]
    [TestCase("openai-compatible", "http://models.invalid/v1")]
    public void AModelWithNoKey_MayBeAskedOverHttp(string provider, string address) =>
        Hold(provider, address, key: "", says: null);

    /// <summary>Only a whole web address is one.</summary>
    [TestCase("192.0.2.20:11434")]
    [TestCase("localhost:11434")]
    [TestCase("models.invalid/v1")]
    [TestCase("ftp://models.invalid")]
    [TestCase("http://")]
    [TestCase("https://models.invalid:port")]
    public void AnAddressThatIsNoWebAddress_IsNamed(string address) => Hold("ollama", address, key: "", Unread);

    /// <summary>A user name or a password has no place in an address, on this computer neither.</summary>
    [TestCase("https://marker-user:marker-word@models.invalid")]
    [TestCase("https://marker-user@models.invalid")]
    [TestCase("http://:marker-word@127.0.0.1:11434")]
    public void AUserInTheAddress_IsRefused(string address) =>
        Hold("ollama", address, key: "", $"{Endpoint} holds a user name or a password");

    /// <summary>Holds what the start says of this model: nothing, or words that start so and quote no value.</summary>
    private static void Hold(string provider, string address, string key, string? says)
    {
        var settings = new ConfigurationBuilder()
            .AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json"))
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                // A model elsewhere would stop the start for the photos, before its address is looked at.
                [PictureConsent.StayHere] = "false",
                ["Llm:Profiles:anthropic:Provider"] = provider,
                [Endpoint] = address,
                ["Llm:Profiles:anthropic:ApiKey"] = key
            })
            .Build();

        var said = BenchComposition.FindWhyNoModel(settings);

        if (says is null)
        {
            Assert.That(said, Is.Null);
            return;
        }

        Assert.Multiple(() =>
        {
            Assert.That(said, Does.StartWith(says));
            Assert.That(said, Does.Not.Contain("marker-"));
            Assert.That(said, Does.Not.Contain("a-key"));
        });
    }
}
