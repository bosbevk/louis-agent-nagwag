namespace Nagwag.Devices.Service.Messages.Lights.Holes;

/// <summary>The output the lights were switched to, and who asked, each by its wire name.</summary>
public sealed record SwitchedHoles(string Output, string Requester);
