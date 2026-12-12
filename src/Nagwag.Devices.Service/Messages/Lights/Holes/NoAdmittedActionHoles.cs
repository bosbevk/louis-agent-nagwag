namespace Nagwag.Devices.Service.Messages.Lights.Holes;

/// <summary>The output the lights' tool was given, by its wire name, when its call came with no action.</summary>
public sealed record NoAdmittedActionHoles(string Output);
