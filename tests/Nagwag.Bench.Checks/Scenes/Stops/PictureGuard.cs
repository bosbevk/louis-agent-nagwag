using System.Text.RegularExpressions;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Checks.Messages.Scenes;

namespace Nagwag.Bench.Checks.Scenes.Stops;

/// <summary>Refuses a request that holds anything of a picture, before it is sent.</summary>
public static partial class PictureGuard
{
    /// <summary>Throws when there is something else than words in it, or words that are or name a picture.</summary>
    public static void Check(IEnumerable<ChatMessage> messages)
    {
        if (messages.SelectMany(message => message.Contents)
            .Any(content => content is not TextContent text || Picture.IsMatch(text.Text)))
            throw new InvalidOperationException(MessageText.Format(SceneTrialText.HoldsAPicture));
    }

    /// <summary>A picture's address, an SVG's image, the Eye's address, a photo's file or a run of base64.</summary>
    [GeneratedRegex(@"data:\s*image|<image\b|nagwag://|\.jpe?g\b|\.png\b|[A-Za-z0-9+/]{120,}", RegexOptions.IgnoreCase)]
    private static partial Regex Picture { get; }
}
