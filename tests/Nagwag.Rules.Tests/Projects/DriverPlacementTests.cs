using System.Reflection;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Devices.Contract.Thermal;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Rules.Tests.Messages;
using Nagwag.Rules.Tests.Projects.CaughtCases;

namespace Nagwag.Rules.Tests.Projects;

/// <summary>
/// Keeps every part's driver where the device can tell real from pretend, since it tells them by their project: a
/// driver lives with the real ones or the pretend ones, and the lights' hardware only with the pretend ones.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class DriverPlacementTests
{
    private const string PartHint =
        "a part's driver lives in Nagwag.Devices.Drivers, or its pretend twin in Nagwag.Devices.Emulators";

    private const string LightsHint = """
                                      the lights' driver may run beside any event flow only while its hardware is
                                      pretend: hold it to the pretend flow, in FittedParts, before real hardware exists
                                      """;

    /// <summary>The contract's project, which declares the parts.</summary>
    private static readonly Assembly Contract = typeof(IReportsHealth).Assembly;

    /// <summary>The real drivers' project.</summary>
    private static readonly Assembly Drivers = typeof(CameraDriver).Assembly;

    /// <summary>The pretend devices' project.</summary>
    private static readonly Assembly Emulators = typeof(PretendCamera).Assembly;

    /// <summary>
    /// Every part's driver in src/ is with the real ones or the pretend ones, and the contract holds interfaces alone.
    /// </summary>
    [Test]
    public void EveryPartsDriver_LivesInTheDriversOrTheEmulators() =>
        Assert.That(PartsOutsideTheirProjects(SourceTypes(), Contract), Is.Empty, PartHint);

    /// <summary>
    /// In src/ only the real camera's driver and the pretend camera are a camera, so whoever adds one says there
    /// whether it may keep its module open, on which the start's check of a movement's photo rests.
    /// </summary>
    [Test]
    public void OnlyTheDriverAndThePretendCamera_AreACamera() =>
        Assert.That(TypesTaking([typeof(ICamera)], SourceTypes()),
            Is.EquivalentTo(new[] { typeof(CameraDriver), typeof(PretendCamera) }));

    /// <summary>Every hardware the lights' driver can run on is a pretend one.</summary>
    [Test]
    public void EveryLightsHardware_IsPretend() =>
        Assert.That(LightsHardwareThatIsNotPretend(SourceTypes()), Is.Empty, LightsHint);

    /// <summary>
    /// A driver, an interface of its own for one, and hardware for the lights, each written in this project, are
    /// named.
    /// </summary>
    [Test]
    public void APartsDriverWrittenElsewhere_IsNamed()
    {
        var planted = typeof(DriverPlacementTests).Assembly.GetTypes();

        Assert.Multiple(() =>
        {
            Assert.That(PartsOutsideTheirProjects(planted, Contract),
                Is.EquivalentTo(new[] { typeof(StraySpeaker), typeof(IStrayCamera) }));
            Assert.That(LightsHardwareThatIsNotPretend(planted), Is.EqualTo(new[] { typeof(StrayLightsHardware) }));
        });
    }

    /// <summary>
    /// A driver written in the contract's project is named, and an interface there isn't. This project stands in for
    /// the contract's, which can't keep a stray of its own.
    /// </summary>
    [Test]
    public void ADriverWrittenInTheContract_IsNamed_AndAnInterfaceThereIsNot()
    {
        var standIn = typeof(DriverPlacementTests).Assembly;

        Assert.That(PartsOutsideTheirProjects(standIn.GetTypes(), standIn),
            Is.EqualTo(new[] { typeof(StraySpeaker) }));
    }

    /// <summary>
    /// The scan works out today's six parts from the contract, and reads the projects their drivers are in, so an
    /// empty answer above means no strays rather than nothing read.
    /// </summary>
    [Test]
    public void TheScan_KnowsTheSixParts_AndFindsTheirDrivers()
    {
        Type[] parts =
        [
            typeof(ICamera), typeof(IAimMount), typeof(IPresenceSensor), typeof(IThermalSensor), typeof(ISpeaker),
            typeof(IInfraredLights)
        ];

        Assert.Multiple(() =>
        {
            Assert.That(PartInterfaces(), Is.SupersetOf(parts));
            Assert.That(TypesTaking(PartInterfaces(), SourceTypes()),
                Is.SupersetOf(new[] { typeof(CameraDriver), typeof(PretendCamera) }));
            Assert.That(TypesTaking([typeof(ILightsHardware)], SourceTypes()),
                Does.Contain(typeof(PretendLightsHardware)));
        });
    }

    /// <summary>
    /// The parts among these types that live where they mayn't, given the project that holds the contract. A driver
    /// may live with the real ones or the pretend ones, and an interface in the contract too.
    /// </summary>
    private static List<Type> PartsOutsideTheirProjects(IEnumerable<Type> types, Assembly contract) =>
        TypesTaking(PartInterfaces(), types)
            .Where(type => type.Assembly != Drivers && type.Assembly != Emulators)
            .Where(type => type.Assembly != contract || !type.IsInterface)
            .ToList();

    /// <summary>The lights' hardware among these types that lives outside the pretend devices.</summary>
    private static List<Type> LightsHardwareThatIsNotPretend(IEnumerable<Type> types) =>
        TypesTaking([typeof(ILightsHardware)], types).Where(type => type.Assembly != Emulators).ToList();

    /// <summary>
    /// The parts of a device: each interface of the contract that reports a health and does something more, so a new
    /// part is held the day it is added.
    /// </summary>
    private static List<Type> PartInterfaces() =>
        TypesTaking([typeof(IReportsHealth)], Contract.GetTypes()).Where(type => type.IsInterface).ToList();

    /// <summary>The types, interfaces too, that take one of these, straight or through another type.</summary>
    private static IEnumerable<Type> TypesTaking(IReadOnlyList<Type> guarded, IEnumerable<Type> types) =>
        types.Where(type => type.GetInterfaces().Any(guarded.Contains));

    /// <summary>Every type in src/, compiled.</summary>
    private static IEnumerable<Type> SourceTypes() =>
        MessageEnums.LoadSourceAssemblies().SelectMany(assembly => assembly.GetTypes());
}
