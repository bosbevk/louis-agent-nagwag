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
/// The head's setting: a pretend head unless it says none, which makes the pretend Eye one without motors, and refused
/// when it is blank, names no head, stands beside the real camera, or the camera fitted can turn after all.
/// </summary>
[NonParallelizable]
public sealed class HeadSettingTests
{
    /// <summary>The environment variable a shell sets the head with.</summary>
    private const string HeadVariable = "Composition__Head";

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
    /// An Eye set up without motors refuses to start on a camera that can turn, and says so. On one that can't, it
    /// starts.
    /// </summary>
    [Test]
    public async Task AFixedEye_OnACameraThatTurns_DoesNotStart_AndSaysWhy()
    {
        var onATurningCamera = await RefusalAsync(new PretendCamera());
        var onAFixedCamera = await RefusalAsync(PretendCamera.WithoutMotors());

        Assert.Multiple(() =>
        {
            Assert.That(onATurningCamera,
                Is.EqualTo(new[] { MessageText.Template(DeviceServiceStartMessage.TurningCameraWithoutAHead) }));
            Assert.That(onAFixedCamera, Is.Null);
        });
    }

    /// <summary>The real camera with no head stops the composition, naming both settings.</summary>
    [Test]
    public void TheRealCamera_WithNoHead_StopsTheComposition()
    {
        var refusal = Assert.Throws<InvalidOperationException>(() =>
            Composed("--Composition:Camera=Real", FixedEye.NoHead));

        Assert.Multiple(() =>
        {
            Assert.That(refusal?.Message,
                Is.EqualTo(MessageText.Template(DeviceServiceStartMessage.RealCameraWithoutAHead)));
            Assert.That(refusal?.Message,
                Does.Contain("Composition:Camera is Real").And.Contain("Composition:Head is None"));
            Assert.DoesNotThrow(() => Composed("--Composition:Camera=Real"));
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

    /// <summary>
    /// Why an Eye set up without motors refused to start on this camera, or nothing when it started.
    /// </summary>
    private static async Task<IEnumerable<string>?> RefusalAsync(ICamera camera)
    {
        var builder = Composed(FixedEye.NoHead).WithCamera(camera);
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
