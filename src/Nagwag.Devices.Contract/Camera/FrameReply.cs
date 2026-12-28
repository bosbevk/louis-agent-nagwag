using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Devices.Contract.Time;
using Nagwag.Devices.Contract.Tools;

namespace Nagwag.Devices.Contract.Camera;

/// <summary>
/// What a program reads of one picture, in the <c>_meta</c> of the picture's link: when it was taken, where the camera
/// faced, whether it had settings of its own, what the camera says of how it took it, and the strip under it.
/// </summary>
/// <param name="TakenAtUtc">The moment the camera took it.</param>
/// <param name="Aim">Where the camera faced, or none for a camera that can't turn.</param>
/// <param name="IsAdjusted">Whether it was asked for with settings of its own, so it isn't the usual picture.</param>
/// <param name="Reading">The camera's own word on its focus, its framing and its light, all without the strip.</param>
/// <param name="Strip">What became of the strip under it, and how high each of the two is.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record FrameReply(
    [property: JsonConverter(typeof(UtcTimeConverter))]
    DateTimeOffset TakenAtUtc,
    AimAngles? Aim,
    bool IsAdjusted,
    PictureReading Reading,
    StripReply Strip)
{
    /// <summary>What it is called in the link's <c>_meta</c>.</summary>
    public const string Key = "nagwag/picture";

    /// <summary>The <c>_meta</c> of this picture's link.</summary>
    public JsonObject WriteMeta() => new() { [Key] = AnswerNote.Write(this) };

    /// <summary>
    /// The picture this <c>_meta</c> tells of. It comes from outside, so one that can't be read is none.
    /// </summary>
    public static FrameReply? FindIn(JsonObject? meta) => AnswerNote.ReadFrom<FrameReply>(meta, Key);
}
