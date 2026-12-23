using System.Text.Json;
using System.Text.Json.Serialization;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;

namespace Nagwag.Bench.Cli.Opening;

/// <summary>
/// Asks the Eye once how it is, and says in one line which Eye this is: its pretend parts, its state and what isn't ok.
/// Only the contract's own words are ever shown, never a text the Eye wrote.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
public static class EyeHealthReader
{
    /// <summary>Where a device serves its health.</summary>
    private const string HealthAddress = "nagwag://health";

    /// <summary>The most bytes one reply of the Eye's may hold: a true health takes about two kilobytes.</summary>
    private const int ReplyBytes = 16 * 1024;

    /// <summary>How long the whole read may take.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Reads a health whole or not at all: a missing value, a word that isn't the contract's and a number in place of
    /// one are each refused, where .NET would otherwise fill in the first part or state there is.
    /// </summary>
    private static readonly JsonSerializerOptions Strict = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    };

    /// <summary>
    /// What the person is told of the Eye at this address. A read that fails is said too, never passed over.
    /// </summary>
    public static Task<string> ReadOpeningAsync(Uri address) => DescribeAsync(ReadHealthAsync(address));

    /// <summary>What the person is told of the health this read brings, or that it brought none.</summary>
    internal static async Task<string> DescribeAsync(Task<string> health)
    {
        try
        {
            var text = await health.WaitAsync(Patience);
            return Describe(JsonSerializer.Deserialize<HealthReply>(text, Strict)!);
        }
        // Whatever went wrong, the person needs to know one thing: nobody can say which answers are real.
        catch (Exception)
        {
            return MessageText.Format(BenchUserText.PretendPartsUnread);
        }
    }

    /// <summary>Reads the health's text from the Eye, straight from this address and no other.</summary>
    private static async Task<string> ReadHealthAsync(Uri address)
    {
        var sockets = new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseProxy = false
        };
        using var http = new HttpClient(new CappedReplyHandler(ReplyBytes, sockets));
        // Its own limit too, so a read nobody waits for any more still ends.
        http.Timeout = Patience;
        var eye = new HttpClientTransportOptions
        {
            Endpoint = address,
            TransportMode = HttpTransportMode.StreamableHttp,
            EnableStandaloneGetStream = false
        };

        await using var client = await McpClient.CreateAsync(new HttpClientTransport(eye, http));
        var health = await client.ReadResourceAsync(HealthAddress);
        return health.Contents.OfType<TextResourceContents>().Single().Text;
    }

    /// <summary>The line for this health: what is pretend and the state, then what isn't ok, if anything.</summary>
    private static string Describe(HealthReply health)
    {
        var notOk = health.Parts
            .Where(part => part.Condition is PartCondition.Degraded or PartCondition.Unavailable)
            .Select(part => $"{part.Part.Wire()} ({part.Reason!.Value.Wire()})")
            .ToList();
        if (notOk.Count == 0) return DescribePretend(health);

        var parts = new PartsNotOkHoles(string.Join(", ", notOk));
        return $"{DescribePretend(health)} {MessageText.Format(BenchUserText.PartsNotOk, parts)}";
    }

    /// <summary>Which parts are pretend, or that none is, and the state the Eye is in.</summary>
    private static string DescribePretend(HealthReply health)
    {
        var state = health.State.Wire();
        if (health.PretendParts.Count == 0)
        {
            var nonePretend = new NoPretendPartsHoles(state);
            return MessageText.Format(BenchUserText.NoPretendParts, nonePretend);
        }

        var pretend = new PretendPartsHoles(string.Join(", ", health.PretendParts.Select(part => part.Wire())), state);
        return MessageText.Format(BenchUserText.PretendParts, pretend);
    }
}
