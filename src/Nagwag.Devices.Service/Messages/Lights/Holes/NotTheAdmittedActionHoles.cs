namespace Nagwag.Devices.Service.Messages.Lights.Holes;

/// <summary>
/// The output the lights' tool was given, by its wire name, and the action its call was let in for, by its wire name.
/// </summary>
public sealed record NotTheAdmittedActionHoles(string Output, string Action);
