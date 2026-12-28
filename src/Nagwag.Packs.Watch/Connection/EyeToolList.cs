using ModelContextProtocol.Protocol;

namespace Nagwag.Packs.Watch.Connection;

/// <summary>What an Eye lists as its tools, for whoever has to know before the agent is made.</summary>
public static class EyeToolList
{
    /// <summary>
    /// The tools the Eye at this address lists; none when it can't be asked within these limits.
    /// </summary>
    public static async Task<IReadOnlyList<Tool>?> ReadAsync(Uri address, long replyBytes, TimeSpan patience)
    {
        using var ending = new CancellationTokenSource(patience);
        try
        {
            var mostBytes = (int)Math.Min(replyBytes, int.MaxValue);
            await using var eye = await EyeConnection.OpenAsync(address, mostBytes, patience, ending.Token);
            var listed = await eye.Client.ListToolsAsync(cancellationToken: ending.Token);
            return [.. listed.Select(tool => tool.ProtocolTool)];
        }
        // Whatever went wrong, the framework asks the same Eye next and says what is wrong with it.
        catch (Exception)
        {
            return null;
        }
    }
}
