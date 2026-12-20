namespace Nagwag.Rules.Tests.Agents;

/// <summary>
/// The one agent the roster treats as an exception, the implementer, which is being retired: the path guard may list
/// it, and the model hook may leave it out although its file exists. The Owners table never holds it.
/// </summary>
public static class ImplementerExceptions
{
    /// <summary>The agent the exceptions are for.</summary>
    public const string Name = "implementer";
}
