using System.Linq.Expressions;
using Nagwag.Devices.Contract.Lights;

namespace Nagwag.Devices.Service.Tests.Lights.CaughtCases;

/// <summary>
/// A caught case for the lights' wall, never run: its only use of the lights' on is an expression tree, which names the
/// on by its token and never calls it.
/// </summary>
internal static class LightsOnInATree
{
    /// <summary>The lights' on, as a tree.</summary>
    private static Expression<Func<IInfraredLights, Task>> TurnOn() =>
        lights => lights.TurnOnAsync(CancellationToken.None);
}
