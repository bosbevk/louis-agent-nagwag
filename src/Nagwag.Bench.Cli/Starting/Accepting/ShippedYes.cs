using LouisAgent.Core.Mcp;
using LouisAgent.Core.Mcp.Listing;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Packs.Watch.Connection;

namespace Nagwag.Bench.Cli.Starting.Accepting;

/// <summary>
/// An Eye gets a yes when its hash is the person's own or is on the list the program ships with. The one hash that
/// matched is laid under the person's setting, so the framework still compares the Eye's tools against it, and
/// nothing is accepted by itself.
/// </summary>
internal static class ShippedYes
{
    /// <summary>Lays the hash the framework holds this kind of Eye to, and says whose yes it is.</summary>
    /// <param name="settings">The program's settings.</param>
    /// <param name="hasNoMotors">Whether the Eye says that it can't turn.</param>
    /// <param name="accepted">The list the program ships with. With none, only the person's setting counts.</param>
    /// <param name="readHash">The hash of what the Eye lists now; none when the Eye can't be asked.</param>
    public static async Task<EyeYes> LayAsync(IConfigurationManager settings, bool hasNoMotors, AcceptedEyes accepted,
        Func<Task<string?>> readHash)
    {
        var setting = EyeTools.HashSettingFor(hasNoMotors);
        var shipped = accepted.For(hasNoMotors);
        if (shipped.Count == 0) return new EyeYes(YesGiver.Unasked);

        var own = settings[setting];
        var isNoHash = !string.IsNullOrWhiteSpace(own) && !IsHash(own);
        var listed = await readHash();
        if (listed is null)
        {
            if (!IsHash(own)) settings[setting] = shipped[0];
            return new EyeYes(YesGiver.Unasked, OwnIsNoHash: isNoHash);
        }

        if (new ServerToolsHash(listed).Matches(own)) return new EyeYes(YesGiver.Persons, listed);

        var isShipped = shipped.Contains(listed);
        // An Eye neither holds is held to a shipped hash it doesn't match, so the framework refuses it.
        settings[setting] = isShipped ? listed : shipped[0];
        return new EyeYes(isShipped ? YesGiver.Releases : YesGiver.Neither, listed, isNoHash);
    }

    /// <summary>Whether this is written as a hash is: 64 hex digits.</summary>
    private static bool IsHash(string? written) =>
        written?.Trim() is { Length: 64 } text && text.All(char.IsAsciiHexDigit);

    /// <summary>
    /// The hash of what the Eye lists now for the agent's tools, asked within the framework's own limits for a list;
    /// none when there is nobody to ask, or no answer.
    /// </summary>
    public static async Task<string?> ReadHashAsync(Uri? eye, IConfiguration settings, bool hasNoMotors, EyeParts parts)
    {
        var limits = settings.GetSection(McpServerLimits.Section).Get<McpServerLimits>();
        if (eye is null || limits is null) return null;

        var listed = await EyeToolList.ReadAsync(eye, limits.ReplyBytes, limits.ConnectTimeout + limits.ListTimeout);
        return listed is null
            ? null
            : ServerToolsHash.Of(listed, EyeTools.FindNames(settings, hasNoMotors, parts)).Value;
    }
}
