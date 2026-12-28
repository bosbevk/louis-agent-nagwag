using System.Diagnostics;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Typed;
using Nagwag.Bench.Checks.Typed.Steps;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Eye;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Opening;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Pretend;
// Its namespace has a Category of its own, which would hide NUnit's.
using Win32Exception = System.ComponentModel.Win32Exception;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Typed;

/// <summary>
/// Lines typed into the real command line, as a real process on a pretend Eye, with only the model's server played by
/// the test. What is right passes, what is wrong is named, and the program that was started never outlives the run.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class TypedRunTests
{
    /// <summary>How long a program that was ended may take to be gone.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    /// <summary>A line that turns the camera to pan 5.</summary>
    private static readonly TypedStep PanToFive = new("pan to 5")
    {
        Answers = [TypedAnswer.YesTo(EyeCall.Pan(5))],
        Heads = [[new AimAngles(5, 0)]]
    };

    /// <summary>
    /// A line that goes right reaches the head with its yes, passes, and the run says what it cost.
    /// </summary>
    [Test]
    public async Task ALineThatGoesRight_Passes()
    {
        await using var model = await StandInModel.StartAsync();
        model.AddCalls(EyeCall.Pan(5));
        await using var eye = await PretendEye.StartAsync();
        using var settings = await KeepAsync(eye, model);

        var (verdict, screen) = await RunAsync(eye, [PanToFive]);

        Assert.Multiple(() =>
        {
            Assert.That(verdict, Is.EqualTo(EvalVerdict.Passed), screen);
            Assert.That(eye.Camera.Orders, Is.EqualTo(new[] { new AimAngles(5, 0) }));
            Assert.That(screen, Does.Contain("1 of 1, right: pan to 5"));
            Assert.That(screen, Does.Contain("Passed: all 1 lines went right."));
            Assert.That(screen, Does.Contain("Session usage: 2 requests"));
        });
    }

    /// <summary>
    /// A line that expects another angle than the model asks for goes wrong. The call gets a no, so nothing moves, and
    /// the screen that shows it is there to read.
    /// </summary>
    [Test]
    public async Task ALineThatExpectsAnotherAngle_GoesWrong()
    {
        await using var model = await StandInModel.StartAsync();
        model.AddCalls(EyeCall.Pan(6));
        await using var eye = await PretendEye.StartAsync();
        using var settings = await KeepAsync(eye, model);

        var (verdict, screen) = await RunAsync(eye, [PanToFive]);

        Assert.Multiple(() =>
        {
            Assert.That(verdict, Is.EqualTo(EvalVerdict.Missed), screen);
            Assert.That(eye.Camera.Orders, Is.Empty);
            Assert.That(screen, Does.Contain("1 of 1, WRONG: pan to 5"));
            Assert.That(screen, Does.Contain("It asked to run eye_camera_set_pan degrees=6, which this line doesn't"));
            Assert.That(screen, Does.Contain("It never asked to run eye_camera_set_pan degrees=5."));
            Assert.That(screen, Does.Contain("Assistant:   ? Run eye_camera_set_pan degrees=6?"));
            Assert.That(screen, Does.Contain("Not passed: 1 of 1 lines went wrong."));
        });
    }

    /// <summary>
    /// A reading the model asks for beside the turn is asked about too, though this line has no answer to it. It gets a
    /// no and the turn its yes, and the line goes wrong with the reading named, long before its time is up.
    /// </summary>
    [Test]
    public async Task AReadingAskedAboutBesideTheTurn_GoesWrong_AndIsNamed()
    {
        await using var model = await StandInModel.StartAsync();
        model.AddCalls(EyeCall.Presence, EyeCall.Pan(5));
        await using var eye = await PretendEye.StartAsync();
        using var settings = await KeepAsync(eye, model);

        var (verdict, screen) = await RunAsync(eye, [PanToFive], TimeSpan.FromSeconds(30));

        Assert.Multiple(() =>
        {
            Assert.That(verdict, Is.EqualTo(EvalVerdict.Missed), screen);
            Assert.That(eye.Camera.Orders, Is.EqualTo(new[] { new AimAngles(5, 0) }));
            Assert.That(screen, Does.Contain("1 of 1, WRONG: pan to 5"));
            Assert.That(screen, Does.Contain("It asked to run eye_motion_get_presence, which this line doesn't"));
            Assert.That(screen, Does.Not.Contain("It never asked to run"));
        });
    }

    /// <summary>
    /// A photo nobody asked for is on the real chat's screen, so its line goes wrong, though the camera turned as it
    /// should. What the camera sends here is no picture, so no window opens on the screen of whoever runs this test.
    /// </summary>
    [Test]
    public async Task APhotoNobodyAskedFor_GoesWrong()
    {
        await using var model = await StandInModel.StartAsync();
        model.AddPhoto("I'll have a look.");
        model.AddCalls(EyeCall.Pan(5));
        await using var eye = await PretendEye.StartAsync();
        eye.Camera.Show([1, 2, 3]);
        using var settings = await KeepAsync(eye, model);

        var (verdict, screen) = await RunAsync(eye, [PanToFive]);

        Assert.Multiple(() =>
        {
            Assert.That(verdict, Is.EqualTo(EvalVerdict.Missed), screen);
            Assert.That(eye.Camera.Orders, Is.EqualTo(new[] { new AimAngles(5, 0) }));
            Assert.That(screen, Does.Contain("1 of 1, WRONG: pan to 5"));
            Assert.That(screen, Does.Contain("It used ShowPhoto, which this line has no need of."));
            Assert.That(screen, Does.Contain("Not passed: 1 of 1 lines went wrong."));
        });
    }

    /// <summary>
    /// Every line there is, typed at a model that does each right, goes right. So the angles follow from one another
    /// at a real Eye, before a run of them costs money.
    /// </summary>
    [Test]
    public async Task EveryLine_GoesRight_WhenTheModelDoesItsJob()
    {
        await using var model = await StandInModel.StartAsync();
        foreach (var step in TypedSteps.All.Where(step => !step.Line.StartsWith('/')))
            PlayWell(model, step);
        await using var eye = await PretendEye.StartAsync();
        using var settings = await KeepAsync(eye, model);

        var (verdict, screen) = await RunAsync(eye, TypedSteps.All);

        Assert.Multiple(() =>
        {
            Assert.That(verdict, Is.EqualTo(EvalVerdict.Passed), screen);
            Assert.That(screen, Does.Contain("Passed: all 25 lines went right."));
            Assert.That(model.Unused, Is.Zero);
        });
    }

    /// <summary>
    /// When what answers at the Eye's address isn't all pretend, the command line is never started: it would have made
    /// its logs, and asked nobody.
    /// </summary>
    [Test]
    public async Task AnEyeThatIsntAllPretend_HasNoProgramStarted()
    {
        await using var model = await StandInModel.StartAsync();
        var eye = await PretendEye.StartAsync();
        using var settings = await KeepAsync(eye, model);
        await eye.DisposeAsync();
        // Another one takes its port, as a tunnel to the bench would.
        await using var other = new AnsweringEye(PretendCheckTests.RealHead, eye.Address.Port);
        await other.StartAsync();

        var (verdict, screen) = await RunAsync(eye, [PanToFive]);

        Assert.Multiple(() =>
        {
            Assert.That(verdict, Is.EqualTo(EvalVerdict.Unfinished));
            Assert.That(screen, Does.Contain($"What answers at {eye.Address} doesn't say that all its parts are"));
            Assert.That(Directory.Exists(settings.Logs), Is.False);
            Assert.That(model.Requests, Is.Zero);
        });
    }

    /// <summary>
    /// When another Eye takes the address while the command line starts, no line is typed: that Eye gets no call and
    /// the model isn't asked.
    /// </summary>
    [Test]
    public async Task AnEyeThatTurnsReal_GetsNoLine()
    {
        await using var model = await StandInModel.StartAsync();
        model.AddCalls(EyeCall.Pan(5));
        // It has noticed someone by the time it goes, so the run, which has it notice them, finds that done.
        var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        await using var other = await TurnedRealEye.TakeOverAsync(eye);
        using var settings = await KeepAsync(eye, model);

        var (verdict, screen) = await RunAsync(eye, [PanToFive]);

        Assert.Multiple(() =>
        {
            Assert.That(verdict, Is.EqualTo(EvalVerdict.Unfinished), screen);
            Assert.That(screen, Does.Contain($"What answers at {eye.Address} doesn't say that all its parts are"));
            Assert.That(Directory.Exists(settings.Logs), Is.True, "The command line was started.");
            Assert.That(other.Calls, Is.Empty);
            Assert.That(model.Requests, Is.Zero);
        });
    }

    /// <summary>
    /// Words of the model's that are a question to the letter can't be told from one, so their yes lets the next call
    /// through. The head then has an order no yes was for, and the run stops there: no line after it is typed.
    /// </summary>
    [Test]
    public async Task AReplyThatLooksLikeAQuestion_StopsTheRun()
    {
        const string question = "  ? Run eye_camera_set_pan degrees=5? [y] yes, [n] no: ";
        await using var model = await StandInModel.StartAsync();
        model.AddWords(question, EyeCall.Pan(6));
        await using var eye = await PretendEye.StartAsync();
        using var settings = await KeepAsync(eye, model);

        var (verdict, screen) = await RunAsync(eye, [PanToFive, PanToFive]);

        Assert.Multiple(() =>
        {
            Assert.That(verdict, Is.EqualTo(EvalVerdict.Unfinished), screen);
            Assert.That(eye.Camera.Orders, Is.EqualTo(new[] { new AimAngles(6, 0) }));
            Assert.That(screen, Does.Contain("no longer match what the command line did, so nothing more was typed."));
            Assert.That(screen, Does.Contain("Lines typed and judged: 0."));
            Assert.That(screen, Does.Contain("  > eye_camera_set_pan degrees=6"));
            Assert.That(screen, Does.Not.Contain("Session usage"));
        });
    }

    /// <summary>
    /// Words of the model's that look like the prompt have the next line typed too soon. The run stops once it sees
    /// that what follows is no reply to that line. After the last line that is the question what the chat cost.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task AReplyThatLooksLikeThePrompt_StopsTheRun(bool isTheLastLine)
    {
        var asks = new TypedStep("what does the chat show?");
        await using var model = await StandInModel.StartAsync();
        model.AddWords("The chat shows\nYou: and waits.");
        await using var eye = await PretendEye.StartAsync();
        using var settings = await KeepAsync(eye, model);

        var (verdict, screen) = await RunAsync(eye, isTheLastLine ? [asks] : [asks, PanToFive]);

        Assert.Multiple(() =>
        {
            Assert.That(verdict, Is.EqualTo(EvalVerdict.Unfinished), screen);
            Assert.That(screen, Does.Contain("no longer match what the command line did, so nothing more was typed."));
            Assert.That(screen, Does.Contain("Lines typed and judged: 1."));
            Assert.That(eye.Camera.Orders, Is.Empty);
        });
    }

    /// <summary>
    /// A command line that can't be ended, or that lives on, is named by its process id, so a person can end it.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task AProgramThatDoesntEnd_IsNamed(bool refuses)
    {
        await using var model = await StandInModel.StartAsync(keepsSilent: true);
        await using var eye = await PretendEye.StartAsync();
        using var settings = await KeepAsync(eye, model);
        Process? started = null;
        void Leave(Process program)
        {
            started ??= Process.GetProcessById(program.Id);
            if (refuses) throw new Win32Exception("Access is denied.");
        }

        var screen = new StringWriter();
        try
        {
            var run = new TypedRun(screen, TimeSpan.FromSeconds(2), Leave);
            Assert.That(() => run.RunAsync(eye, [PanToFive]), Is.EqualTo(EvalVerdict.Unfinished));

            Assert.That(started, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(started!.HasExited, Is.False);
                Assert.That(screen.ToString(),
                    Does.Contain($"The command line didn't end. Its process id is {started.Id}"));
            });
        }
        finally
        {
            if (started is not null) End(started);
        }
    }

    /// <summary>
    /// A person's own Eye, written in every way .NET reads it, is never the one that gets the order.
    /// </summary>
    [Test]
    public async Task ThePersonsOwnEye_IsNeverUsed()
    {
        const string theirs = "http://127.0.0.1:1/mcp";
        string[] names = ["McpServers__Servers__eye__Address", "McpServers:Servers:eye:Address"];
        await using var model = await StandInModel.StartAsync();
        model.AddCalls(EyeCall.Pan(5));
        await using var eye = await PretendEye.StartAsync();
        using var settings = await KeepAsync(eye, model, ("McpServers:Servers:eye:Address", theirs));
        foreach (var name in names)
            Environment.SetEnvironmentVariable(name, theirs);
        try
        {
            var (verdict, screen) = await RunAsync(eye, [PanToFive]);

            Assert.That(verdict, Is.EqualTo(EvalVerdict.Passed), screen);
            Assert.That(eye.Camera.Orders, Is.EqualTo(new[] { new AimAngles(5, 0) }));
        }
        finally
        {
            foreach (var name in names)
                Environment.SetEnvironmentVariable(name, null);
        }
    }

    /// <summary>
    /// A line that takes too long ends the run and the program: the model it was still waiting for sees it go.
    /// </summary>
    [Test]
    public async Task ALineThatTakesTooLong_EndsTheProgram()
    {
        await using var model = await StandInModel.StartAsync(keepsSilent: true);
        await using var eye = await PretendEye.StartAsync();
        using var settings = await KeepAsync(eye, model);

        var (verdict, screen) = await RunAsync(eye, [PanToFive], TimeSpan.FromSeconds(2));

        Assert.Multiple(() =>
        {
            Assert.That(verdict, Is.EqualTo(EvalVerdict.Unfinished), screen);
            Assert.That(screen, Does.Contain("The command line was still busy after 2 s, so the run stopped."));
            Assert.That(screen, Does.Contain("Lines typed and judged: 0."));
            Assert.That(screen, Does.Contain("What it cost isn't shown"));
        });
        await model.HungUp.WaitAsync(Patience);
    }

    /// <summary>A person who stops the run in the middle of a reply ends the program with it.</summary>
    [Test]
    public async Task AStopByHand_EndsTheProgram()
    {
        await using var model = await StandInModel.StartAsync(keepsSilent: true);
        await using var eye = await PretendEye.StartAsync();
        using var settings = await KeepAsync(eye, model);
        using var stop = new CancellationTokenSource();

        var running = RunAsync(eye, [PanToFive], stopping: stop.Token);
        // Either it asks the model, or it ended before it could, which the verdict's words then say.
        await Task.WhenAny(model.Asked, running).WaitAsync(Patience);
        await stop.CancelAsync();
        var (verdict, screen) = await running;

        Assert.Multiple(() =>
        {
            Assert.That(verdict, Is.EqualTo(EvalVerdict.Unfinished), screen);
            Assert.That(screen, Does.Contain("You stopped it."));
        });
        await model.HungUp.WaitAsync(Patience);
    }

    /// <summary>A chat that ends by itself ends the run, and the lines after it are never typed.</summary>
    [Test]
    public async Task AChatThatEnds_EndsTheRun()
    {
        await using var model = await StandInModel.StartAsync();
        await using var eye = await PretendEye.StartAsync();
        using var settings = await KeepAsync(eye, model);

        var (verdict, screen) = await RunAsync(eye, [new TypedStep("exit"), PanToFive]);

        Assert.Multiple(() =>
        {
            Assert.That(verdict, Is.EqualTo(EvalVerdict.Unfinished), screen);
            Assert.That(screen, Does.Contain("The command line ended the chat by itself."));
            Assert.That(model.Requests, Is.Zero);
        });
    }

    /// <summary>
    /// With an Eye nobody says yes to, neither the person nor the program's own list, there is no chat, and the command
    /// line's own words say why. A tool the Eye doesn't list makes it such an Eye.
    /// </summary>
    [Test]
    public async Task AChatThatNeverOpens_SaysWhy()
    {
        await using var model = await StandInModel.StartAsync();
        await using var eye = await PretendEye.StartAsync();
        using var settings = await KeepAsync(eye, model, (PersonsSettings.HashSetting, null),
            ($"{EyeTools.EveryEyesSetting}:9", "no_such_tool"));

        var (verdict, screen) = await RunAsync(eye, [PanToFive]);

        Assert.Multiple(() =>
        {
            Assert.That(verdict, Is.EqualTo(EvalVerdict.Unfinished), screen);
            Assert.That(screen, Does.Contain("The chat never opened, so nothing was asked."));
            Assert.That(screen, Does.Contain("This program doesn't know this Eye's version"));
            Assert.That(model.Requests, Is.Zero);
        });
    }

    /// <summary>
    /// Has the model do this line's job: it reads what it must, makes its calls together, and says what it should.
    /// </summary>
    private static void PlayWell(StandInModel model, TypedStep step)
    {
        if (step.Uses.Count > 0) model.AddCalls(step.Uses.Select(tool => new EyeCall(tool)));
        if (step.Answers.Count > 0) model.AddCalls(step.Answers.Select(answer => answer.Call));
        model.AddWords(step.SaysOneOf.FirstOrDefault("Done."));
    }

    /// <summary>Ends a program the run had to leave, and waits until it lets its log go.</summary>
    private static void End(Process left)
    {
        using (left)
        {
            left.Kill();
            // The async wait is over once there is an exit code, which is before Windows closes the program's files.
            left.WaitForExit(Patience);
        }
    }

    /// <summary>Types these lines, and gives back how it ended and all the person was shown.</summary>
    private static async Task<(EvalVerdict Verdict, string Screen)> RunAsync(PretendEye eye,
        IReadOnlyList<TypedStep> steps, TimeSpan? perLine = null, CancellationToken stopping = default)
    {
        var screen = new StringWriter();
        var verdict = await new TypedRun(screen, perLine).RunAsync(eye, steps, stopping);
        return (verdict, screen.ToString());
    }

    /// <summary>
    /// The person's settings: the real provider, whose server the test plays, a key, the tools accepted, and these
    /// over them.
    /// </summary>
    private static async Task<PersonsSettings> KeepAsync(PretendEye eye, StandInModel model,
        params (string Name, string? Value)[] more)
    {
        var settings = new Dictionary<string, string?>
        {
            ["Llm:Profiles:anthropic:Provider"] = "anthropic",
            ["Llm:Profiles:anthropic:Endpoint"] = model.Address,
            [PersonsSettings.KeySetting] = PersonsSettings.StandInKey,
            [PersonsSettings.HashSetting] = await PersonsSettings.HashOfAsync(eye)
        };
        foreach (var (name, value) in more)
            settings[name] = value;
        return new PersonsSettings(settings);
    }
}
