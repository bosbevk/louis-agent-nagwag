using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Service.Tools.Adjusting.Focusing;
using Nagwag.Devices.Service.Tools.Adjusting.Reading;

namespace Nagwag.Devices.Service.Tools.Adjusting;

/// <summary>
/// Reads what a caller sent for one picture with settings of its own, or says what is wrong with it. Nothing is ever
/// ignored or moved inside a limit, so a picture that comes is the one that was asked for.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal static class AdjustedPictureReader
{
    /// <summary>The picture asked for within these limits, or the one mistake the caller hears of.</summary>
    public static bool TryRead(
        IDictionary<string, JsonElement>? sent,
        PictureLimits limits,
        [NotNullWhen(true)] out PictureRequest? request,
        [NotNullWhen(false)] out string? refusal)
    {
        request = null;
        refusal = SentGroup.FindHalfCharacter(sent);
        if (refusal is not null)
            return false;

        var call = SentGroup.ReadFrom(typeof(AdjustedPictureArguments), sent);

        // One mistake is named, always in this order whatever order the values came in. Nothing is read as a record
        // before the last of these, so the serializer never has anything to refuse in words of its own.
        refusal = call.FindUnknownName() ?? FindMistakeOfFocus(call) ?? call.FindWrongValue();
        if (refusal is not null)
            return false;

        var arguments = ArgumentForm.Read<AdjustedPictureArguments>(call.Sent);
        refusal = arguments.FindMistake(limits);
        if (refusal is not null)
            return false;

        request = arguments.ToRequest();
        return true;
    }

    /// <summary>
    /// What is wrong with the focus as a whole: that it is no group, its mode, or a value of another mode, or nothing.
    /// </summary>
    private static string? FindMistakeOfFocus(SentGroup call)
    {
        if (!call.TryFind(nameof(AdjustedPictureArguments.Focus), out var focus))
            return null;

        return focus.FindMistake() ?? FocusArguments.FindMistakeOfMode(SentGroup.GroupOf(focus));
    }
}
