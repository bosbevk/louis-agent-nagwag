using System.Globalization;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Cli.Messages.Holes.Spotter;
using Nagwag.Bench.Cli.Messages.Spotter;

namespace Nagwag.Bench.Cli.Spotting.Wire;

/// <summary>
/// The one thing the spotter can be asked: to look at the photo of a number. Anything else in the words, or a second
/// message, is no request at all, so a number in somebody else's text never leads to a photo.
/// </summary>
internal static class SpotterAsk
{
    /// <summary>The words that ask for this photo.</summary>
    public static string TextOf(long number)
    {
        var asked = new PhotoAskedHoles(number);
        return MessageText.Format(SpotterAskText.PhotoAsked, asked);
    }

    /// <summary>
    /// The number this request asks for, or none when it isn't one message with just those words. The system's own
    /// words, which the framework puts before every turn, are passed over.
    /// </summary>
    public static long? FindNumber(IEnumerable<ChatMessage> messages)
    {
        ChatMessage[] said = [.. messages.Where(message => message.Role != ChatRole.System)];
        if (said is not [{ Contents: [TextContent { Text: { } text }] } only]) return null;
        if (only.Role != ChatRole.User) return null;

        var last = text[(text.LastIndexOf(' ') + 1)..];
        if (!long.TryParse(last, NumberStyles.None, CultureInfo.InvariantCulture, out var number)) return null;

        // Written out again and compared, so only the very words the spotter's agent uses are taken.
        return text == TextOf(number) ? number : null;
    }
}
