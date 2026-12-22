using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Messages.Start;
using Nagwag.Devices.Service.Messages.Start.Holes;
using Nagwag.Devices.Service.Tests.Control.Events;

namespace Nagwag.Devices.Service.Tests.Hosting.Composition;

/// <summary>
/// A real part runs only beside the pretend event flow: any real driver, however it was given and whatever order the
/// parts came in, stops the build beside another flow, in words that name each real part.
/// </summary>
public sealed class RealPartsFlowTests
{
    /// <summary>The setting that composes the camera with its real driver.</summary>
    private const string RealCameraArgument = "--Composition:Camera=Real";

    /// <summary>The setting that composes the camera with its real presence driver.</summary>
    private const string RealPresenceArgument = "--Composition:Presence=Real";

    /// <summary>The real camera's two parts, as a refusal names them.</summary>
    private const string CameraParts = "camera_module, head_position";

    /// <summary>The real presence driver's two parts, as a refusal names them.</summary>
    private const string PresenceParts = "radar, heat_sensor";

    /// <summary>A real camera composed beside a flow that isn't the pretend one stops the build.</summary>
    [Test]
    public async Task RealCamera_OnAFlowThatIsNotPretend_StopsTheBuild()
    {
        var builder = Composed(new FlowReaderTests.ScriptedFlow(), RealCameraArgument);

        Assert.That(await RefusalOfAsync(builder), Is.EqualTo(WordsFor(CameraParts)));
    }

    /// <summary>
    /// A real camera composed on the pretend flow, then given another flow before it is built, still stops the build.
    /// </summary>
    [Test]
    public async Task RealCamera_WithAnotherFlowGivenAfterTheComposition_StopsTheBuild()
    {
        var builder = Composed(new PretendEventFlow(), RealCameraArgument)
            .WithEventFlow(new FlowReaderTests.ScriptedFlow());

        Assert.That(await RefusalOfAsync(builder), Is.EqualTo(WordsFor(CameraParts)));
    }

    /// <summary>
    /// The real camera's driver given as it is, with no composition, beside another flow stops the build too.
    /// </summary>
    [Test]
    public async Task TheRealCameraDriver_GivenAsItIs_BesideAnotherFlow_StopsTheBuild()
    {
        var driver = new CameraDriver(new PretendCameraHardware(), new CameraLog(NullLogger<CameraLog>.Instance),
            TimeProvider.System);
        var builder = CompleteCamera.Create(driver, new PretendPresenceSensor(), new PretendThermalSensor(),
            new PretendSpeaker(), new FlowReaderTests.ScriptedFlow());

        Assert.That(await RefusalOfAsync(builder), Is.EqualTo(WordsFor(CameraParts)));
    }

    /// <summary>
    /// Real presence beside a flow that isn't the pretend one stops the build before anything is built, so the real
    /// radar never runs beside a real board.
    /// </summary>
    [Test]
    public async Task RealPresence_OnAFlowThatIsNotPretend_StopsTheBuild()
    {
        var builder = Composed(new FlowReaderTests.ScriptedFlow(), RealPresenceArgument);

        Assert.That(await RefusalOfAsync(builder), Is.EqualTo(WordsFor(PresenceParts)));
    }

    /// <summary>
    /// Real presence composed on the pretend flow, then given another flow before it is built, still stops the build.
    /// </summary>
    [Test]
    public async Task RealPresence_WithAnotherFlowGivenAfterTheComposition_StopsTheBuild()
    {
        var builder = Composed(new PretendEventFlow(), RealPresenceArgument)
            .WithEventFlow(new FlowReaderTests.ScriptedFlow());

        Assert.That(await RefusalOfAsync(builder), Is.EqualTo(WordsFor(PresenceParts)));
    }

    /// <summary>With both real, the refusal names all four of their parts, not only the first driver's.</summary>
    [Test]
    public async Task RealCameraAndPresence_OnAFlowThatIsNotPretend_NamesAllFourParts()
    {
        var builder = Composed(new FlowReaderTests.ScriptedFlow(), RealCameraArgument, RealPresenceArgument);

        Assert.That(await RefusalOfAsync(builder), Is.EqualTo(WordsFor($"{CameraParts}, {PresenceParts}")));
    }

    /// <summary>
    /// A real camera replaced by the pretend one before the build is no longer there, so the device builds on any flow.
    /// </summary>
    [Test]
    public async Task ARealCameraReplacedByThePretendOne_BuildsOnAnyFlow()
    {
        var builder = Composed(new FlowReaderTests.ScriptedFlow(), RealCameraArgument).WithCamera(new PretendCamera());

        Assert.That(await RefusalOfAsync(builder), Is.Empty);
    }

    /// <summary>
    /// A device whose camera and presence are pretend builds beside any flow, its lights fitted too, since their
    /// protecting driver is real but the hardware under it is not.
    /// </summary>
    [Test]
    public async Task PretendParts_OnAFlowThatIsNotPretend_StillBuild()
    {
        var builder = Composed(new FlowReaderTests.ScriptedFlow(), "--Composition:Camera=Pretend",
            "--Composition:Presence=Pretend");

        Assert.That(await RefusalOfAsync(builder), Is.Empty);
    }

    /// <summary>
    /// The lights' driver is let off only while no real hardware exists for it: the day a class in the drivers' project
    /// drives real lights, this fails until the lights are held to the rule like every other part.
    /// </summary>
    [Test]
    public void TheLightsExemption_HoldsOnlyWhileNoRealLightsHardwareExists()
    {
        var realLights = typeof(CameraDriver).Assembly.GetTypes()
            .Where(type => type.IsClass && type.IsAssignableTo(typeof(ILightsHardware)));

        Assert.That(realLights, Is.Empty);
    }

    /// <summary>The camera's composition on this flow, with these arguments.</summary>
    private static DeviceHostBuilder Composed(IEventFlow flow, params string[] args) =>
        CameraComposition.Compose(CompleteCamera.Arguments(args), flow);

    /// <summary>The words a build is refused with when these parts are real beside another flow.</summary>
    private static string WordsFor(string parts)
    {
        var real = new RealPartsWithoutPretendFlowHoles(parts);
        return MessageText.Format(DeviceServiceStartMessage.RealPartsWithoutPretendFlow, real);
    }

    /// <summary>The words this build is refused with, or none when it builds; what it built is let go.</summary>
    private static async Task<string> RefusalOfAsync(DeviceHostBuilder builder)
    {
        DeviceHost service;
        try
        {
            service = CompositionTests.Built(builder, out _);
        }
        catch (InvalidOperationException refusal)
        {
            return refusal.Message;
        }

        await service.DisposeAsync();
        return "";
    }
}
