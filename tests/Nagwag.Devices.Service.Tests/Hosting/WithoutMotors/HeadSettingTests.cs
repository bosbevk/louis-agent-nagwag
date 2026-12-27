using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Hosting.Composition;
using Nagwag.Devices.Service.Messages.Start;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Hosting.Composition;

namespace Nagwag.Devices.Service.Tests.Hosting.WithoutMotors;

/// <summary>
/// The head's setting: a pretend head unless it says none, which makes the Eye one without motors, as the real camera
/// needs. It is refused when it is blank, names no head, or goes against the camera fitted.
/// </summary>
[NonParallelizable]
public sealed class HeadSettingTests
{
    /// <summary>The environment variable a shell sets the head with.</summary>
    private const string HeadVariable = "Composition__Head";

    /// <summary>The setting that asks for the pretend head.</summary>
    private const string PretendHead = "--Composition:Head=Pretend";

    /// <summary>What a device set up without motors says of a camera that can turn.</summary>
    private const string SetUpWithoutMotors =
        """
        The device was put together without motors, as Composition:Head at None asks, but its camera can turn, so the
        device service did not start. Give it a camera without motors, or set Composition:Head to Pretend.
        """;

    /// <summary>What a device set up to turn says of a camera without motors.</summary>
    private const string SetUpToTurn =
        """
        The device was put together to turn, as Composition:Head at Pretend asks, but its camera has no motors, so the
        device service did not start. Give it a camera that turns, or set Composition:Head to None.
        """;

    /// <summary>What the composition says of the real camera with a pretend head.</summary>
    private const string RealCameraWithAHead =
        """
        Composition:Camera is Real, and the real camera has no motors, but Composition:Head is Pretend, which it also is
        when it is left out. So the device service did not start. Set Composition:Head to None.
        """;

    private static readonly TimeSpan Patience = FixedEye.Patience;

    /// <summary>With no head setting at all, the Eye is the moving one.</summary>
    [Test]
    public void NoSetting_ChoosesTheMovingEye()
    {
        var composition = CompositionOptions.From(new ConfigurationBuilder().Build());

        Assert.Multiple(() =>
        {
            Assert.That(composition.Head, Is.EqualTo(HeadSource.Pretend));
            Assert.That(composition.ToProfile(), Is.SameAs(DeviceProfile.Camera));
        });
    }

    /// <summary>
    /// With no head, in either case, the composition fits a camera that can't turn, watches, and names the seven parts
    /// it runs as pretend, a head not among them.
    /// </summary>
    [TestCase("None")]
    [TestCase("none")]
    public async Task NoHead_ComposesAnEyeWithoutMotors(string word)
    {
        await using var service = CompositionTests.Built(Composed($"--Composition:Head={word}"), out var server);
        var states = service.Services.GetRequiredService<CameraStates>();

        await service.StartAsync().WaitAsync(Patience);
        await ControllerRig.UntilAsync(() => states.Current == OperatingState.Watching, "The camera's watch");
        await using var client = await InMemoryDeviceHost.ConnectAsync(server).WaitAsync(Patience);
        var pretend = await CompositionTests.PretendPartsAsync(client);

        Assert.Multiple(() =>
        {
            Assert.That(service.Services.GetRequiredService<ICamera>().Reach.IsFixed, Is.True);
            Assert.That(pretend,
                Is.EqualTo(new[]
                {
                    "camera_module", "radar", "heat_sensor", "thermal_sensor", "infrared_lights", "speaker",
                    "board_link"
                }));
        });
    }

    /// <summary>
    /// An Eye set up without motors refuses to start on a camera that can turn, one set up to turn refuses a camera
    /// that can't, and each says what to set. On the camera its kind asks for, each starts.
    /// </summary>
    [Test]
    public async Task AWrongKind_StopsTheStart_BothWays()
    {
        var fixedOnATurningCamera = await RefusalAsync(new PretendCamera(), FixedEye.NoHead);
        var movingOnAFixedCamera = await RefusalAsync(PretendCamera.WithoutMotors(), PretendHead);
        var fixedOnAFixedCamera = await RefusalAsync(PretendCamera.WithoutMotors(), FixedEye.NoHead);
        var movingOnATurningCamera = await RefusalAsync(new PretendCamera(), PretendHead);

        Assert.Multiple(() =>
        {
            Assert.That(fixedOnATurningCamera, Is.EqualTo(new[] { SetUpWithoutMotors }));
            Assert.That(movingOnAFixedCamera, Is.EqualTo(new[] { SetUpToTurn }));
            Assert.That(fixedOnAFixedCamera, Is.Null);
            Assert.That(movingOnATurningCamera, Is.Null);
        });
    }

    /// <summary>
    /// The real camera has no motors, so with a pretend head it stops the composition, whether that is asked for or
    /// comes from saying nothing of the head. The words say what to set, and set so it composes.
    /// </summary>
    [TestCase(PretendHead)]
    [TestCase]
    public void TheRealCamera_WithAPretendHead_StopsTheComposition(params string[] head)
    {
        const string realCamera = "--Composition:Camera=Real";

        var refusal = Assert.Throws<InvalidOperationException>(() => OnTheseAlone([realCamera, .. head]));

        Assert.Multiple(() =>
        {
            Assert.That(refusal?.Message, Is.EqualTo(RealCameraWithAHead));
            Assert.DoesNotThrow(() => OnTheseAlone([realCamera, FixedEye.NoHead]));
        });
    }

    /// <summary>
    /// A word that names no head, a number or a real one among them, stops the composition, naming the key.
    /// </summary>
    [TestCase("Garage")]
    [TestCase("Real")]
    [TestCase("1")]
    public void AWordThatNamesNoHead_StopsTheComposition_NamingTheKey(string word)
    {
        var refusal = Assert.Throws<InvalidOperationException>(() => Composed($"--Composition:Head={word}"));

        Assert.That(refusal?.Message, Does.Contain("Composition:Head"));
    }

    /// <summary>A blank word is refused in its own words, never read as the first head there is.</summary>
    [TestCase("")]
    [TestCase("  ")]
    public void ABlankHead_StopsTheComposition(string word)
    {
        var refusal = Assert.Throws<InvalidOperationException>(() => Composed($"--Composition:Head={word}"));

        Assert.That(refusal?.Message, Is.EqualTo(MessageText.Template(DeviceServiceStartMessage.HeadSettingBlank)));
    }

    /// <summary>No head left in the environment, as a shell may leave it, never takes a test's head away.</summary>
    [Test]
    public async Task NoHeadInTheEnvironment_LeavesATestsCameraTurning()
    {
        var left = Environment.GetEnvironmentVariable(HeadVariable);
        Environment.SetEnvironmentVariable(HeadVariable, "None");
        try
        {
            await using var service = CompositionTests.Built(Composed(), out _);

            Assert.That(service.Services.GetRequiredService<ICamera>().Reach.IsFixed, Is.False);
        }
        finally
        {
            Environment.SetEnvironmentVariable(HeadVariable, left);
        }
    }

    /// <summary>The camera composed as its program composes it, with these arguments.</summary>
    private static DeviceHostBuilder Composed(params string[] args) =>
        CameraComposition.Compose(CompleteCamera.Arguments(args), new PretendEventFlow());

    /// <summary>What these arguments choose with no other setting there.</summary>
    private static CompositionOptions OnTheseAlone(string[] args) =>
        CompositionOptions.From(new ConfigurationBuilder().AddCommandLine(args).Build());

    /// <summary>
    /// Why an Eye with this setting of its head refused to start on this camera, or nothing when it started.
    /// </summary>
    private static async Task<IEnumerable<string>?> RefusalAsync(ICamera camera, string head)
    {
        var builder = Composed(head).WithCamera(camera);
        try
        {
            // The refusal comes as the service is built, or at the latest as it starts.
            await using var service = CompositionTests.Built(builder, out _);
            await service.StartAsync().WaitAsync(Patience);
            return null;
        }
        catch (OptionsValidationException refused)
        {
            return refused.Failures;
        }
    }
}
