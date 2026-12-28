using Nagwag.Bench.ScriptedSsh;

// Asked to hold, it is the chat: it opens a line with this same program as its ssh, and stays until it is killed.
if (args is ["holds", var port]) return await HeldLine.HoldAsync(int.Parse(port));

return await PlayedSsh.PlayAsync(args);
