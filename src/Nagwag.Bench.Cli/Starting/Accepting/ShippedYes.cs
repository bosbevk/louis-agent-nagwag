using LouisAgent.Core.Mcp;
using LouisAgent.Core.Mcp.Listing;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Packs.Watch.Connection;

namespace Nagwag.Bench.Cli.Starting.Accepting;

/// <summary>
/// The release's own yes to an Eye, for a person who set none. It only ever lays a hash from the list the program
/// ships with, so the framework still compares the Eye's tools against it, and nothing is accepted by itself.
/// </summary>
internal static class ShippedYes
{
    /// <summary>Lays the shipped hash for this kind of Eye under the setting the person would have set.</summary>
    /// <param name="settings">The program's settings.</param>
    /// <param name="hasNoMotors">Whether the Eye says that it can't turn.</param>
    /// <param name="accepted">The list the program ships with.</param>
    /// <param name="readHash">The hash of what the Eye lists now; none when the Eye can't be asked.</param>
    /// <returns>The hash of an Eye that isn't on the list; none for any other.</returns>
    public static async Task<string?> LayAsync(IConfigurationManager settings, bool hasNoMotors, AcceptedEyes accepted,
        Func<Task<string?>> readHash)
    {
        var setting = EyeTools.HashSettingFor(hasNoMotors);
        var shipped = accepted.For(hasNoMotors);
        if (!string.IsNullOrWhiteSpace(settings[setting]) || shipped.Count == 0) return null;

        var listed = await readHash();
        var isShipped = listed is not null && shipped.Contains(listed);
        // An Eye that isn't on the list is held to one that is, so the framework refuses it.
        settings[setting] = isShipped ? listed : shipped[0];
        return isShipped ? null : listed;
    }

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
