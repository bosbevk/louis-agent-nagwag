using System.ComponentModel;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Service.Tools.Adjusting.Focusing;
using Nagwag.Devices.Service.Tools.Adjusting.Reading;

namespace Nagwag.Devices.Service.Tools.Adjusting;

/// <summary>
/// Everything a caller may ask of one picture, in groups that may each be left out. What the caller is shown as the
/// tool's schema is made from these records, and so is what is read.
/// </summary>
internal sealed record AdjustedPictureArguments
{
    /// <summary>Where it is to be sharp.</summary>
    [Description("Where the picture is to be sharp. Left out, the lens stays at its usual place.")]
    public FocusArguments? Focus { get; init; }

    /// <summary>What it shows and how wide it comes.</summary>
    [Description("""
        What part of the view the picture shows, and how wide it comes. Left out, the whole view at its usual width.
        """)]
    public FramingArguments? Picture { get; init; }

    /// <summary>How light it is.</summary>
    [Description("How light the picture is. Left out, as the camera judges.")]
    public LightArguments? Light { get; init; }

    /// <summary>How it is finished.</summary>
    [Description("How the picture is finished. Left out, as usual.")]
    public FinishArguments? Finish { get; init; }

    /// <summary>The first value past a limit of this camera, in the schema's order, or nothing.</summary>
    public string? FindMistake(PictureLimits limits) =>
        Focus?.FindMistake(ArgumentForm.NameOf(nameof(Focus)), limits.Lens)
        ?? Picture?.FindMistake(ArgumentForm.NameOf(nameof(Picture)))
        ?? Light?.FindMistake()
        ?? Finish?.FindMistake();

    /// <summary>
    /// The picture asked for, once nothing is wrong with it. With no group at all it is the usual one.
    /// </summary>
    public PictureRequest ToRequest()
    {
        var usual = PictureRequest.Usual;
        return new PictureRequest
        {
            Focus = Focus?.ToFocus() ?? usual.Focus,
            Framing = Picture?.ToFraming() ?? usual.Framing,
            Light = Light?.ToLight() ?? usual.Light,
            Finish = Finish?.ToFinish() ?? usual.Finish
        };
    }
}
