using System.Reflection;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.FastPhotos;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Hosting.Fitting;
using Nagwag.Devices.Service.Tests.Gate.CaughtCases;
using Nagwag.Devices.Service.Tests.Scanning;

namespace Nagwag.Devices.Service.Tests.Gate;

/// <summary>
/// The gate stays the only judge of a call: in the service's compiled assembly, the permissions' check is reached from
/// the gates and a watch's own conditions, and the action's resolving from the tool gate alone, so no tool decides a
/// call for itself, and Watching is opened for a picture in one place. A method reached by a name in a string, through
/// GetMethod, CreateDelegate or UnsafeAccessor, is out of any instruction scan's reach.
/// </summary>
public sealed class OnlyTheGateJudgesTests
{
    // Each method's instructions are read, a lambda's or an async method's counted as the type they are written in, and
    // the scan is seen catching a call, a lambda and an expression tree.


    /// <summary>The check of whether a state allows an action.</summary>
    private static readonly MethodBase Allows = typeof(CallPermissions).GetMethod(nameof(CallPermissions.Allows))!;

    /// <summary>The reading of a call as one action.</summary>
    private static readonly MethodBase TryResolve = typeof(ToolActions).GetMethod(nameof(ToolActions.TryResolve))!;

    /// <summary>The opening of Watching for a picture.</summary>
    private static readonly MethodBase WithPictures =
        typeof(CallPermissions).GetMethod(nameof(CallPermissions.WithPicturesInWatching))!;

    /// <summary>The service's compiled assembly, the one the scan reads.</summary>
    private static readonly Assembly Service = typeof(ToolGate).Assembly;

    /// <summary>
    /// Whether a state allows an action is asked by the two gates, and by a watch before each photo nobody called for.
    /// </summary>
    [Test]
    public void ThePermissionsCheck_IsCalledFromTheGatesAndAWatchAlone() =>
        Assert.That(CallerScan.CallersOf(Service, Allows),
            Is.EquivalentTo(new[] { typeof(ToolGate), typeof(ReadGate), typeof(EyeConditions) }));

    /// <summary>What a call does is read by the tool gate alone.</summary>
    [Test]
    public void TheActionsResolving_IsCalledFromTheGateAlone() =>
        Assert.That(CallerScan.CallersOf(Service, TryResolve), Is.EqualTo(new[] { typeof(ToolGate) }));

    /// <summary>
    /// Watching is opened for a picture where the gates are put in place alone, which asks the bench's switch first.
    /// </summary>
    [Test]
    public void OpeningWatchingForPictures_IsAskedForWhereTheGatesAreMadeAlone() =>
        Assert.That(CallerScan.CallersOf(Service, WithPictures), Is.EqualTo(new[] { typeof(CallGates) }));

    /// <summary>
    /// The scan finds each where it is: in this class's caught case, a lambda and an async method counted as this
    /// class, and in <see cref="PermissionsInATree"/>, an expression tree.
    /// </summary>
    [Test]
    public void TheScan_CatchesOneOfEach()
    {
        var tests = typeof(OnlyTheGateJudgesTests).Assembly;

        Assert.Multiple(() =>
        {
            Assert.That(CallerScan.CallersOf(tests, Allows), Does.Contain(typeof(OnlyTheGateJudgesTests)));
            Assert.That(CallerScan.CallersOf(tests, Allows), Does.Contain(typeof(PermissionsInATree)));
            Assert.That(CallerScan.CallersOf(tests, TryResolve), Does.Contain(typeof(OnlyTheGateJudgesTests)));
        });
    }

    /// <summary>
    /// A tree that reads another assembly's field, as <see cref="PermissionsInATree"/> holds, names no method, so the
    /// scan passes over it.
    /// </summary>
    [Test]
    public void TheScan_PassesOverATreeOfAField() =>
        Assert.That(() => CallerScan.CallersOf(typeof(PermissionsInATree).Assembly, Allows), Throws.Nothing);

    /// <summary>
    /// The caught case, never run: a lambda asks the permissions, and an async method resolves a call, so the scan has
    /// one of each to find inside a type the compiler made.
    /// </summary>
    private static async Task<bool> CaughtCaseAsync()
    {
        var asks = () => CallPermissions.Camera.Allows(OperatingState.Boot, DeviceAction.AudioSpeak);
        await Task.Yield();
        return asks() && ToolActions.TryResolve(DeviceTool.AudioSpeak, null, out _, out _);
    }
}
