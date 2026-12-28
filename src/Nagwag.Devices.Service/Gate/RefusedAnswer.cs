using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Tools;

namespace Nagwag.Devices.Service.Gate;

/// <summary>
/// The answer to a call that was refused or cut off: the words the caller reads, marked as the tool's error, and
/// beside them a code when a program may act on why.
/// </summary>
public static class RefusedAnswer
{
    /// <summary>
    /// A refusal in these words, with the seconds left when the device can tell. Whoever refuses must say whether it
    /// has a code, so none is ever left out by oversight.
    /// </summary>
    public static CallToolResult Create(string words, ToolRefusal? code, int? secondsLeft = null)
    {
        var said = new TextContentBlock { Text = words };
        return new CallToolResult
        {
            IsError = true,
            Content = [said],
            Meta = code is { } known ? RefusalNote.MetaOf(known, secondsLeft) : null
        };
    }
}
