using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Speech;
using Nagwag.Devices.Service.Messages.Speech.Holes;

namespace Nagwag.Devices.Service.Speech;

/// <summary>
/// How much the speaker will say: how many characters at once, how long before it is cut off, how long it rests
/// after, and how loud. It says whether a text may be spoken, and if not, why.
/// </summary>
/// <remarks>
/// The numbers are ours, picked to be safe rather than measured, and they will be measured on the real speaker. They
/// are held in code, as the port is, so no setting can make the device say more or say it louder.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed record SpeechLimits(int MaxCharacters, TimeSpan Deadline, TimeSpan Cooldown, int VolumePercent)
{
    /// <summary>At most 200 characters, cut off after 15 seconds, then a 5-second rest, at a volume of 70.</summary>
    public static SpeechLimits Default { get; } = new(
        MaxCharacters: 200,
        Deadline: TimeSpan.FromSeconds(15),
        Cooldown: TimeSpan.FromSeconds(5),
        VolumePercent: 70);

    /// <summary>
    /// Takes a text the speaker may say: not blank, not too long as a person counts it, and plain words on one
    /// line. Otherwise it says why not.
    /// </summary>
    public bool TryAccept(string text, [MaybeNullWhen(true)] out string refusal)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Refuse(MessageText.Template(SpeechToolMessage.Blank), out refusal);

        // A person counts what they see, so an emoji or a letter with its accent is one character, however many
        // UTF-16 units the string spends on it.
        var characters = new StringInfo(text).LengthInTextElements;
        if (characters > MaxCharacters)
        {
            var tooLong = new TooLongHoles(characters, MaxCharacters);
            return Refuse(MessageText.Format(SpeechToolMessage.TooLong, tooLong), out refusal);
        }

        // An angle bracket is how markup such as SSML starts, so none is let through to the speech engine.
        if (text.AsSpan().ContainsAny('<', '>'))
            return Refuse(MessageText.Template(SpeechToolMessage.NotPlain), out refusal);

        if (text.Any(char.IsControl))
            return Refuse(MessageText.Template(SpeechToolMessage.ControlCharacter), out refusal);

        refusal = null;
        return true;
    }

    /// <summary>Says no, with why.</summary>
    private static bool Refuse(string why, out string refusal)
    {
        refusal = why;
        return false;
    }
}
