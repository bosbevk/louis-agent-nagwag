using System.Text.Json;
using System.Text.Json.Serialization;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Packs.Watch.Connection;

namespace Nagwag.Packs.Watch.Health;

/// <summary>
/// Asks the Eye how it is, and gives back its health in the contract's own words, or the kind of failure when it
/// couldn't be read whole.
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
            var health = JsonSerializer.Deserialize<HealthReply>(text, Strict);
            return health is not null && IsWhole(health) ? HealthRead.Of(health) : throw new JsonException();
        }
        // Whatever went wrong, whoever asked needs to know that nobody can say which answers are real.
        catch (Exception failure)
        {
            return HealthRead.Unread(failure);
        }
    }

    /// <summary>
    /// Whether the lists have no hole in them, and the state and each pretend part are ones the contract knows.
    /// </summary>
    private static bool IsWhole(HealthReply health) =>
        // The strict options miss these: an empty place in a list, and two names in one text, which .NET adds up.
        Enum.IsDefined(health.State)
        && health.PretendParts.All(Enum.IsDefined)
        && health.Parts.All(part => part is not null)
        && health.Monitoring.All(fault => fault is not null);

    /// <summary>Asks the Eye for its health, at this address and no other, and gives the answer's text.</summary>
    private static async Task<string> AskAsync(Uri? address)
    {
        // With no address there is nobody to ask.
        ArgumentNullException.ThrowIfNull(address);

        // The connection has the same limit in time, so a read nobody waits for any more still ends.
        await using var eye = await EyeConnection.OpenAsync(address, ReplyBytes, Patience, CancellationToken.None);
        var health = await eye.Client.ReadResourceAsync(HealthReply.Address);
        return health.Contents.OfType<TextResourceContents>().Single().Text;
    }
}
