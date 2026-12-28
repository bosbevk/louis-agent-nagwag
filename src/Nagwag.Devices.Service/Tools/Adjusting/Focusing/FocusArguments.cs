using System.ComponentModel;
using System.Text.Json.Serialization;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Service.Messages.AdjustedPicture;
using Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Arguments;
using Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Limits;
using Nagwag.Devices.Service.Tools.Adjusting.Reading;

namespace Nagwag.Devices.Service.Tools.Adjusting.Focusing;

/// <summary>Where one picture is to be sharp, as a caller asks for it.</summary>
internal sealed record FocusArguments(
    [property: JsonRequired]
    [property: Description("""
        held keeps the lens at its usual place. automatic has the camera look for focus, which takes longer. at_distance
        sends the lens to lens_dioptres.
        """)]
    FocusMode Mode)
{
    /// <summary>The one mode each value goes with, in the schema's order.</summary>
    private static readonly (string Property, FocusMode Mode)[] ModeOfEachValue =
    [
        (nameof(Range), FocusMode.Automatic),
        (nameof(Speed), FocusMode.Automatic),
        (nameof(Window), FocusMode.Automatic),
        (nameof(LensDioptres), FocusMode.AtDistance)
    ];

    /// <summary>How near and far a search looks.</summary>
    [Description("""
        Only with automatic: how near and far it looks. normal leaves out what is very near, macro is only what is near,
        full is everything. Left out, normal.
        """)]
    public FocusRange? Range { get; init; }

    /// <summary>How fast a search moves the lens.</summary>
    [Description("""
        Only with automatic: fast is quicker than normal and may settle less well. Left out, normal.
        """)]
    public FocusSpeed? Speed { get; init; }

    /// <summary>The part a search focuses on.</summary>
    [Description("""
        Only with automatic: the part to focus on, as shares of the whole view, also when the picture shows only a part.
        Left out, the part the picture shows, or the camera's usual window for the whole view.
        """)]
    public PartArguments? Window { get; init; }

    /// <summary>The distance the lens is sent to.</summary>
    [Description("""
        Only with at_distance, and needed there: 1 divided by the distance in metres. So 0 is far away, 2 is half a
        metre and 10 is 10 cm.
        """)]
    public double? LensDioptres { get; init; }

    /// <summary>
    /// Why the mode can't be read, or which value goes with another mode, or nothing. Nothing of the group is read
    /// before this.
    /// </summary>
    public static string? FindMistakeOfMode(SentGroup focus)
    {
        if (!focus.TryFind(nameof(Mode), out var sentMode))
        {
            var missing = new ModeMissingHoles(SentValue.ListChoicesOf(typeof(FocusMode)));
            return MessageText.Format(AdjustedPictureToolMessage.ModeMissing, missing);
        }

        return sentMode.FindMistake() ?? FindValueOfAnotherMode(focus, ArgumentForm.Read<FocusMode>(sentMode.Sent));
    }

    /// <summary>Which of these is past its limit or missing, or nothing.</summary>
    public string? FindMistake(string path, LensReach reach)
    {
        var window = ArgumentForm.PathOf(path, ArgumentForm.NameOf(nameof(Window)));
        if (Window?.FindMistake(window, ViewArea.ShortestSide) is { } mistake)
            return mistake;
        if (Mode == FocusMode.AtDistance && LensDioptres is null)
            return MessageText.Template(AdjustedPictureToolMessage.LensDistanceMissing);
        if (LensDioptres is not { } dioptres || reach.Allows(dioptres))
            return null;

        var pastLimit = LensPastLimitHoles.HolesOf(dioptres, reach);
        return MessageText.Format(AdjustedPictureToolMessage.LensPastLimit, pastLimit);
    }

    /// <summary>The focus asked for, once nothing is wrong with it.</summary>
    public PictureFocus ToFocus() =>
        Mode switch
        {
            FocusMode.Held => new PictureFocus.Held(),
            FocusMode.Automatic => new PictureFocus.Automatic(Range ?? FocusRange.Normal, Speed ?? FocusSpeed.Normal)
            {
                Window = Window?.ToArea()
            },
            FocusMode.AtDistance => new PictureFocus.AtDistance(LensDioptres!.Value),
            _ => throw new ArgumentOutOfRangeException(nameof(Mode), Mode, null)
        };

    /// <summary>Names the first value sent that goes with another mode than this one, or nothing.</summary>
    private static string? FindValueOfAnotherMode(SentGroup focus, FocusMode mode)
    {
        foreach (var (property, right) in ModeOfEachValue)
        {
            if (right == mode || !focus.TryFind(property, out var value)) continue;

            var misplaced = new NotWithThisModeHoles(value.Path, mode.Wire(), right.Wire());
            return MessageText.Format(AdjustedPictureToolMessage.NotWithThisMode, misplaced);
        }

        return null;
    }
}
