using System.Text.Json;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Tools;

namespace Nagwag.Packs.Watch.Noticing.Asking;

/// <summary>What one ask of the Eye told about its two sensors: whether each notices something now.</summary>
/// <param name="MotionSensor">The motion sensor's yes or no, or null when there is no reading of it.</param>
/// <param name="Radar">The radar's yes or no, or null when there is no reading of it.</param>
internal sealed record PresenceAnswer(bool? MotionSensor, bool? Radar)
{
    /// <summary>
    /// Reads an answer whole or not at all, so a half without its yes or no is an error, never the no .NET would fill
    /// in.
    /// </summary>
    private static readonly JsonSerializerOptions Strict = new(JsonSerializerDefaults.Web)
    {
        AllowDuplicateProperties = false,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    };

    /// <summary>Whether the Eye answered at all, whatever it said.</summary>
    public bool EyeAnswered { get; private init; } = true;

    /// <summary>No answer: nobody was asked, or nobody answered in time.</summary>
    public static PresenceAnswer Nothing { get; } = new(MotionSensor: null, Radar: null) { EyeAnswered = false };

    /// <summary>The Eye answered, and there is no reading in what it said.</summary>
    public static PresenceAnswer Unread { get; } = new(MotionSensor: null, Radar: null);

    /// <summary>The Eye answered, but lets nobody read its sensors in the state it is in.</summary>
    public static PresenceAnswer Refused { get; } = new(MotionSensor: null, Radar: null) { IsRefused = true };

    /// <summary>Whether the Eye refused. That is no reading either, but it shows that the Eye is there.</summary>
    public bool IsRefused { get; private init; }

    /// <summary>
    /// What this answer of the Eye's presence tool tells. Only an error whose code names the Eye's state is a refusal,
    /// and any other is no reading.
    /// </summary>
    /// <exception cref="JsonException">It isn't the shape of a reading.</exception>
    public static PresenceAnswer ReadFrom(CallToolResult answer)
    {
        if (answer.IsError is true) return IsByState(RefusalNote.FindIn(answer.Meta)) ? Refused : Unread;
        if (answer.StructuredContent?.Deserialize<Halves>(Strict) is not { } halves) return Unread;

        // The Eye calls its motion sensor the heat sensor. An empty half stays empty: it is neither a yes nor a no.
        return new PresenceAnswer(halves.Heat?.Detected, halves.Radar?.Detected);
    }

    /// <summary>
    /// Whether this refusal is due to the Eye's state: the one it is in, or one it left while it was asked.
    /// </summary>
    private static bool IsByState(ToolRefusal? code) => code is ToolRefusal.StateRefused or ToolRefusal.StateChanged;

    /// <summary>The two halves of the Eye's own reply, each empty while its sensor gives no reading.</summary>
    private sealed record Halves(RadarReading? Radar, HeatReading? Heat);
}
