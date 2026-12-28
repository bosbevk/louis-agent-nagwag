using System.Text.Json;
using System.Text.Json.Serialization;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Noticed;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Packs.Watch.Connection;

namespace Nagwag.Packs.Watch.Health;

/// <summary>
/// Asks the Eye how it is, and gives back its health in the contract's own words, or the kind of failure when it
/// couldn't be read whole.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
public static class EyeHealthReader
{
    /// <summary>
    /// Reads a health whole or not at all: a missing value, a word that isn't the contract's and a number in place of
    /// one are each refused, where .NET would otherwise fill in the first part or state there is. A name that stands
    /// twice is refused too, where .NET would keep the last.
    /// </summary>
    private static readonly JsonSerializerOptions Strict = new(JsonSerializerDefaults.Web)
    {
        AllowDuplicateProperties = false,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    };

    /// <summary>
    /// Reads the health of the Eye at this address. It never throws: a read that fails is one that says so, with no
    /// health in it, and so is a read with no address to ask at.
    /// </summary>
    public static async Task<HealthRead> ReadAsync(Uri? address, EyeHealthLimits limits)
    {
        using var ending = new CancellationTokenSource();
        var read = await ReadAsync(AskAsync(address, limits, ending.Token), limits);
        // The read is over, given up on or not, and so is the asking.
        await ending.CancelAsync();
        return read;
    }

    /// <summary>
    /// The read a program opens with. An Eye that has just started can be slow to answer its first ask, so one that
    /// failed is tried once more, with the same wait, before it counts as unread.
    /// </summary>
    public static Task<HealthRead> ReadOpeningAsync(Uri? address, EyeHealthLimits limits) =>
        ReadOpeningAsync(() => ReadAsync(address, limits));

    /// <summary>The same, over whatever reads once.</summary>
    internal static async Task<HealthRead> ReadOpeningAsync(Func<Task<HealthRead>> read)
    {
        var first = await read();
        return first.Health is null ? await read() : first;
    }

    /// <summary>What this answer of the Eye's comes to, once it is there.</summary>
    internal static async Task<HealthRead> ReadAsync(Task<string> answer, EyeHealthLimits limits)
    {
        try
        {
            var text = await answer.WaitAsync(limits.Patience);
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
    /// Whether the lists have no hole in them, the state, the picture switch and each pretend part are ones the
    /// contract knows, and what the heat lets the camera do and the newest event, where there is one, can be true.
    /// </summary>
    private static bool IsWhole(HealthReply health)
    {
        // The strict options miss these: an empty place in a list, and two names in one text, which .NET adds up. Two
        // that add up to a third name still pass, and readiness and the held work aren't looked at here.
        return Enum.IsDefined(health.State)
            && Enum.IsDefined(health.PicturesInWatching)
            && health.PretendParts.All(Enum.IsDefined)
            && health.Parts.All(part => part is not null)
            && health.Monitoring.All(fault => fault is not null)
            && health.Warmth.Temperatures.All(temperature => temperature is not null)
            && (health.Warmth.Camera is null || CanBeTrue(health.Warmth.Camera))
            && (health.NewestEvent is null || CanBeTrue(health.NewestEvent, health.State));
    }

    /// <summary>
    /// Whether the heat can let a camera do this for this reason: all it is asked, with no reason, or less, with one of
    /// the two that heat has. It is stopped exactly while its last stop has no end.
    /// </summary>
    private static bool CanBeTrue(CameraHeatReply camera)
    {
        bool isStopGoingOn = camera.LastStop is { EndedAtUtc: null };
        if (isStopGoingOn != camera.Stage is WarmthStage.Stopped) return false;

        return camera switch
        {
            { Stage: WarmthStage.Normal, Reason: null } => true,
            {
                Stage: WarmthStage.Slowed or WarmthStage.Stopped,
                Reason: PartReason.Overheated or PartReason.HeatUnread
            } => true,
            _ => false
        };
    }

    /// <summary>
    /// Whether an Eye in this state can have opened this event: one or more of the presence sensors noticed it, each
    /// named once, and it drives the Eye only where an event can.
    /// </summary>
    private static bool CanBeTrue(NoticedEvent noticed, OperatingState state)
    {
        var sensors = noticed.NoticedBy;
        return sensors.Count > 0
            && sensors.All(IPresenceSensor.Parts.Contains)
            && sensors.Distinct().Count() == sensors.Count
            && (!noticed.IsDriving || DrivingStates.Includes(state));
    }

    /// <summary>
    /// Asks the Eye for its health, at this address and no other, and gives the answer's text. It asks until it is told
    /// to stop.
    /// </summary>
    private static async Task<string> AskAsync(Uri? address, EyeHealthLimits limits, CancellationToken ending)
    {
        // With no address there is nobody to ask.
        ArgumentNullException.ThrowIfNull(address);

        await using var eye = await EyeConnection.OpenAsync(address, limits.ReplyBytes, limits.Patience, ending);
        var health = await eye.Client.ReadResourceAsync(HealthReply.Address, cancellationToken: ending);
        return health.Contents.OfType<TextResourceContents>().Single().Text;
    }
}
