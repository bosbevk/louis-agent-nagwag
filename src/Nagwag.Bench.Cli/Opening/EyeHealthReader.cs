using System.Text.Json;
using System.Text.Json.Serialization;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Opening;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;

namespace Nagwag.Bench.Cli.Opening;

/// <summary>
/// Asks the Eye how it is, and says in one line which Eye that is: its pretend parts, its state, what isn't ok and what
/// it can't see. Only the contract's own words are ever shown, never a text the Eye wrote.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
public static class EyeHealthReader
{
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
    /// Reads the health of the Eye at this address. It never throws: a read that fails is one that says so, with no
    /// health in it, and so is a read with no address to ask at.
    /// </summary>
    public static Task<HealthRead> ReadAsync(Uri? address) => ReadAsync(AskAsync(address));

    /// <summary>What this answer of the Eye's comes to, once it is there.</summary>
    internal static async Task<HealthRead> ReadAsync(Task<string> answer)
    {
        try
        {
            var text = await answer.WaitAsync(Patience);
            var health = JsonSerializer.Deserialize<HealthReply>(text, Strict) ?? throw new JsonException();
            return new HealthRead(health, Describe(health));
        }
        // Whatever went wrong, the person needs to know that nobody can say which answers are real. The failure is
        // named by its type alone, since its message may hold words the Eye wrote.
        catch (Exception failure)
        {
            var unread = new PretendPartsUnreadHoles(failure.GetType().Name);
            return new HealthRead(null, MessageText.Format(BenchUserText.PretendPartsUnread, unread));
        }
    }

    /// <summary>Asks the Eye for its health, at this address and no other, and gives the answer's text.</summary>
    private static async Task<string> AskAsync(Uri? address)
    {
        // With no address there is nobody to ask.
        ArgumentNullException.ThrowIfNull(address);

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
        var health = await client.ReadResourceAsync(HealthReply.Address);
        return health.Contents.OfType<TextResourceContents>().Single().Text;
    }

    /// <summary>
    /// The line for this health: what is pretend and the state, then what isn't ok and what the Eye can't see, if
    /// anything.
    /// </summary>
    private static string Describe(HealthReply health)
    {
        string?[] said = [DescribePretend(health), DescribeNotOk(health), DescribeUnseen(health)];
        return string.Join(' ', said.Where(line => line is not null));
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

    /// <summary>The parts that are worse than they should be, each with its reason; nothing when none is.</summary>
    private static string? DescribeNotOk(HealthReply health)
    {
        var notOk = health.Parts
            .Where(part => part.Condition is PartCondition.Degraded or PartCondition.Unavailable)
            .Select(part => $"{part.Part.Wire()} ({part.Reason!.Value.Wire()})")
            .ToList();
        if (notOk.Count == 0) return null;

        var parts = new PartsNotOkHoles(string.Join(", ", notOk));
        return MessageText.Format(BenchUserText.PartsNotOk, parts);
    }

    /// <summary>
    /// The parts the Eye can't see now, each with the watching that fails; nothing when it sees them all.
    /// </summary>
    private static string? DescribeUnseen(HealthReply health)
    {
        var unseen = health.Monitoring
            .SelectMany(fault => fault.Parts, (fault, part) => $"{part.Wire()} ({fault.Monitor.Wire()})")
            .ToList();
        if (unseen.Count == 0) return null;

        var parts = new PartsUnseenHoles(string.Join(", ", unseen));
        return MessageText.Format(BenchUserText.PartsUnseen, parts);
    }
}
