using Nagwag.Devices.Contract.Camera.Pictures.Settings;

namespace Nagwag.Devices.Contract.Camera.Pictures;

/// <summary>
/// What one picture is asked for with: settings of its own, which hold for that picture alone. A request that asks
/// for nothing special is the camera's usual picture.
/// </summary>
/// <remarks>
/// Parameter Object: a picture's settings travel as one value from whoever asks to the camera's port, so a new group
/// of them is a new property here and no call changes.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record PictureRequest
{
    /// <summary>The camera's own usual picture, with nothing asked of it.</summary>
    public static PictureRequest Usual { get; } = new();

    /// <summary>Where it is to be sharp; the lens held as always, unless it is asked otherwise.</summary>
    public PictureFocus Focus { get; init; } = new PictureFocus.Held();

    /// <summary>What part of the view it shows and how wide it comes; all of it unless asked otherwise.</summary>
    public PictureFraming Framing { get; init; } = new();

    /// <summary>How much lighter or darker it is; as the camera judges unless asked otherwise.</summary>
    public PictureLight Light { get; init; } = new();

    /// <summary>How it is finished; as usual unless asked otherwise.</summary>
    public PictureFinish Finish { get; init; } = new();

    /// <summary>
    /// Whether this is a camera's refusal of a request it can't follow, which it gives before it begins anything, so no
    /// photo was taken. Every camera names the request in it.
    /// </summary>
    public static bool IsRefusedBy(Exception thrown) =>
        thrown is ArgumentOutOfRangeException { ParamName: RefusedName };

    /// <summary>What every camera calls its request, in each call that takes one.</summary>
    private const string RefusedName = "request";
}
