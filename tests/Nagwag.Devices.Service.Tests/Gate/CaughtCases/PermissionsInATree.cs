using System.Linq.Expressions;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Gate.Actions;

namespace Nagwag.Devices.Service.Tests.Gate.CaughtCases;

/// <summary>
/// A caught case for the gate's wall, never run: its only use of the permissions' check is an expression tree, which
/// names the check by its token and never calls it. Beside it, a tree that reads another assembly's field, a token the
/// scan must pass over.
/// </summary>
internal static class PermissionsInATree
{
    /// <summary>Whether Boot allows the speaker, asked as a tree.</summary>
    private static Expression<Func<bool>> Asks() =>
        () => CallPermissions.Camera.Allows(OperatingState.Boot, DeviceAction.AudioSpeak);

    /// <summary>The empty string, read as a tree: a field of .NET's own, named by its token.</summary>
    private static Expression<Func<string>> Empty() => () => string.Empty;
}
