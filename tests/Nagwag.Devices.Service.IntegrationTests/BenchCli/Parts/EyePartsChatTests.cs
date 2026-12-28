using System.Diagnostics;
using LouisAgent.Choices;
using LouisAgent.SessionStream.Wire.Requests.Approvals;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Typed;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;
using Nagwag.Devices.Service.IntegrationTests.WatchPack.Noticing;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Noticing;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing.MovementStage;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Parts;

/// <summary>What the settings say an Eye has: the tools the AI is offered, and the sensors listened to.</summary>
[Category("Integration")]
[NonParallelizable]
public class EyePartsChatTests
{
    /// <summary>What the committed file itself says of the parts, laid over a test chat's "every part".</summary>
    private static Dictionary<string, string?> CommittedParts =>
        ChatProgram.Committed.GetSection(EyeParts.Section).AsEnumerable()
            .Where(setting => setting.Value is not null).ToDictionary();

    /// <summary>
    /// With the settings as they are committed, the AI of the Eye without motors is offered the picture and presence
    /// tools and the chat's own, and no turn, heat camera or speech.
    /// </summary>
    [Test]
    public async Task WithOnlyCameraMotionSensorAndRadar_TheAiIsOfferedNoTurnNoHeatNoSpeech()
    {
        await using var eye = await PretendEye.StartAsync(hasNoMotors: true);

        await BenchChat.RunOnAsync(hasNoMotors: true, CommittedParts, async chat =>
        {
            await chat.CallAsync(EyeCall.Presence);

            var offered = new[]
            {
                "GetToday", "ShowPhoto", "DescribeView", "ReadEyeTemperatures", "eye_motion_get_presence",
                "eye_camera_capture_frame"
            };
            Assert.That(chat.Offered, Is.EquivalentTo(offered));
        });
    }

    /// <summary>A call of a tool that isn't offered is made all the same, and reaches no Eye.</summary>
    [Test]
    public async Task AToolCallOutsideTheList_ReachesNoEye()
    {
        await using var eye = await PretendEye.StartAsync();

        await BenchChat.RunAsync(CommittedParts, async chat =>
        {
            foreach (var call in new[] { EyeCall.Speak("Hello."), EyeCall.WarmPlaces })
            {
                var outcome = await chat.CallAsync(call);
                if (outcome.Asked.Count > 0) await chat.AnswerAsync(ApprovalChoice.Approved, outcome);
            }
        });

        Assert.Multiple(() =>
        {
            Assert.That(eye.Calls.CountOf(DeviceTool.AudioSpeak.Wire()), Is.Zero);
            Assert.That(eye.Calls.CountOf(DeviceTool.ThermalGetHotspots.Wire()), Is.Zero);
        });
    }

    /// <summary>
    /// The real program listens to the sensor the settings say the Eye has, and to that one alone: what the other says
    /// is in no line of the log.
    /// </summary>
    [TestCase(EyePart.Radar, "by the motion sensor.")]
    [TestCase(EyePart.MotionSensor, "by the radar.")]
    public async Task ASensorThatIsNo_IsNotListenedTo(EyePart missing, string noticedBy)
    {
        using var program = new ChatProgram();
        await using var eye = await PretendEye.StartAsync();
        var hash = await ChatProgram.HashOfAsync(hasNoMotors: false);
        var start = program.PrepareForTheEye((EyeTools.MovingHashSetting, hash),
            (EyeParts.SettingOf(missing), "false"));

        await ChatProgram.RunToItsEndAsync(start, exitCode: 0, async input =>
        {
            await UntilAsync(() => eye.Calls.CountOf(DeviceTool.MotionGetPresence.Wire()) >= 2, "An ask");
            eye.Presence.Sense(Reading(someone: true));
            await UntilAsync(() => ReadLog(program).Contains(SomethingNoticed), "The line in the log");
            await input.WriteLineAsync("exit");
        });

        Assert.That(ReadLog(program).Split('\n').Where(line => line.Contains(SomethingNoticed)),
            Has.One.Items.And.All.Contains(noticedBy));
    }

    /// <summary>With neither sensor no listening starts, so the Eye is asked for no reading.</summary>
    [Test]
    public async Task WithNoSensor_TheRealProgram_ListensToNothing()
    {
        using var program = new ChatProgram();
        await using var eye = await PretendEye.StartAsync();
        var none = new EyeParts([EyePart.MotionSensor, EyePart.Radar]);
        var hash = await ChatProgram.HashOfAsync(hasNoMotors: false, none);
        var start = program.PrepareForTheEye((EyeTools.MovingHashSetting, hash),
            (EyeParts.SettingOf(EyePart.MotionSensor), "false"), (EyeParts.SettingOf(EyePart.Radar), "false"));

        // Longer than several asks of a listener take.
        await ChatProgram.RunToItsEndAsync(start, exitCode: 0, _ => Task.Delay(TimeSpan.FromSeconds(4)));

        Assert.That(eye.Calls.CountOf(DeviceTool.MotionGetPresence.Wire()), Is.Zero);
    }

    /// <summary>
    /// With one sensor no photo opens by itself, though both notice somebody: there is never a movement of both.
    /// </summary>
    [Test]
    public async Task ASensorThatIsNo_BringsNoPhoto([Values(NoticingSensors.MotionSensor, NoticingSensors.Radar)]
        NoticingSensors listened)
    {
        await using var eye = await StartInAnAlertAsync();
        using var photos = new Nagwag.Bench.Testing.Photos.PretendPhotos();
        var log = new LineLog();

        await BenchChat.RunAsync(photos, async chat =>
        {
            var opening = await EyeHealthReader.ReadAsync(eye.Address, EyeHealthLimits.Default);
            await using var listening = chat.Pack!.StartListening(opening, opensPhotos: true,
                EventPhotoLimits.Default, log, _ => { }, listened);
            await PassAsksAsync(eye, 2);
            await MoveAsync(eye, log, movement: 1);
            // Far longer than the look for the event and a photo take here.
            await Task.Delay(EventPhotoLimits.Default.LookFor + TimeSpan.FromSeconds(2));

            Assert.That(eye.Camera.PicturesAsked, Is.Zero);
        });
    }

    /// <summary>
    /// A list with no tool left on it stops the start, before any question. It never stands for every tool the Eye has.
    /// </summary>
    [Test]
    public async Task WithNoToolLeft_TheRealProgram_StopsBeforeAnyQuestion()
    {
        using var program = new ChatProgram();
        await using var eye = await PretendEye.StartAsync(hasNoMotors: true);
        // The Eye without motors, whose one list is cut down to the tools of parts that aren't there.
        var start = program.PrepareForTheEye((EyeTools.FixedHashSetting, new string('a', 64)),
            ("McpServers:Servers:eye:Tools:0", "audio_speak"), ("McpServers:Servers:eye:Tools:1", "audio_speak"),
            ("McpServers:Servers:eye:Tools:2", "thermal_get_hotspots"),
            ("McpServers:Servers:eye:Tools:3", "thermal_get_hotspots"),
            (EyeParts.SettingOf(EyePart.Speaker), "false"), (EyeParts.SettingOf(EyePart.HeatCamera), "false"));

        // Not through the program's own run to a stop, which holds that no stack trace is shown: this one has the
        // framework's own fault on the screen as it is.
        using var running = Process.Start(start)!;
        running.StandardInput.Close();
        var errors = running.StandardError.ReadToEndAsync();
        var shown = running.StandardOutput.ReadToEndAsync();
        using var patience = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        try
        {
            await running.WaitForExitAsync(patience.Token);
        }
        finally
        {
            if (!running.HasExited) running.Kill(entireProcessTree: true);
        }

        var (said, asked) = (await errors, await shown);
        Assert.Multiple(() =>
        {
            Assert.That(running.ExitCode, Is.Not.Zero);
            Assert.That(said, Does.Contain("McpServers:Servers:eye:Tools names no tool"));
            Assert.That(asked, Does.Not.Contain(ChatProgram.Prompt));
        });
    }

    /// <summary>
    /// A person's own parts change nothing for the runs that have to be the same on every computer: the evals and the
    /// typed lines are given every part, and the hash they accept is the whole list's.
    /// </summary>
    [Test]
    public void APersonsParts_ChangeNoEvalsFirstRequest()
    {
        var everyNo = EyeParts.EveryPartSettings.ToDictionary(set => set.Key, string? (_) => "false");
        using var persons = new PersonsSettings(everyNo);

        using var evals = EvalsSettings.CreateBuilder().Configuration;
        var typed = TypedProgram.Prepare(new Uri("http://127.0.0.1:5100/mcp"), persons.Root);

        Assert.Multiple(() =>
        {
            Assert.That(EyeParts.ReadFrom(evals).Missing, Is.Empty);
            Assert.That(evals.GetSection(EyeTools.EveryEyesSetting).Get<string[]>(), Is.Not.Empty);
            foreach (var (setting, value) in EyeParts.EveryPartSettings)
                Assert.That(typed.Environment[setting.Replace(":", "__")], Is.EqualTo(value));
        });
    }

    /// <summary>All that is in the program's log by now, which it may still have open.</summary>
    private static string ReadLog(ChatProgram program)
    {
        var folder = Path.Combine(program.Folder, "logs");
        if (!Directory.Exists(folder)) return "";

        return string.Concat(Directory.GetFiles(folder, "*.log", SearchOption.AllDirectories).Select(path =>
        {
            using var file = new StreamReader(
                new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
            return file.ReadToEnd();
        }));
    }
}
