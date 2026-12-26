using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Pretend;
using Nagwag.Bench.Testing;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Sets;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Eye;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Opening;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Pretend;
using Nagwag.Testing;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals;

/// <summary>
/// The host an eval runs on reads the settings a person's own terminal does, and gives orders to the pretend Eye it was
/// handed and to nothing else.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class LiveBenchTests
{
    /// <summary>An address a person may have set for the Eye on their bench.</summary>
    private const string AnotherEye = "http://127.0.0.1:1/mcp";

    /// <summary>
    /// The key comes from the user secrets of the bench's command line, though another program asks for it. Without it
    /// the setting that should hold it is named.
    /// </summary>
    [Test]
    public void TheKey_ComesFromTheCommandLinesOwnSecrets()
    {
        using (var _ = new PersonsSettings(new Dictionary<string, string?>
        {
            [PersonsSettings.KeySetting] = PersonsSettings.StandInKey
        }))
        {
            Assert.That(EvalsSettings.CreateBuilder().Configuration[PersonsSettings.KeySetting],
                Is.EqualTo(PersonsSettings.StandInKey));
            Assert.That(EvalsSettings.FindWhatIsMissing(), Is.Null);
        }

        using (var _ = new PersonsSettings([]))
            Assert.That(EvalsSettings.FindWhatIsMissing(), Does.Contain(PersonsSettings.KeySetting));
    }

    /// <summary>
    /// A setting this machine holds as a variable is out of the way while the stand-in stands, whichever of the two
    /// ways .NET reads it is written, and is back afterwards.
    /// </summary>
    [TestCase("Llm:Profiles:anthropic:Model")]
    [TestCase("Llm__Profiles__anthropic__Model")]
    public void ThisMachinesOwnSetting_IsOutOfTheWay(string name)
    {
        Environment.SetEnvironmentVariable(name, "a-model-of-this-machine");
        try
        {
            using (var _ = new PersonsSettings([]))
                Assert.That(EvalsSettings.CreateBuilder().Configuration["Llm:Profiles:anthropic:Model"],
                    Is.EqualTo("claude-haiku-5-5"));

            Assert.That(Environment.GetEnvironmentVariable(name), Is.EqualTo("a-model-of-this-machine"));
        }
        finally
        {
            Environment.SetEnvironmentVariable(name, null);
        }
    }

    /// <summary>The committed settings are the command line's, wherever the program was started.</summary>
    [Test]
    public void TheSettings_AreTheCommandLines()
    {
        using var settings = new PersonsSettings([]);

        var builder = EvalsSettings.CreateBuilder();

        Assert.Multiple(() =>
        {
            Assert.That(builder.Environment.ContentRootPath.TrimEnd(Path.DirectorySeparatorChar),
                Is.EqualTo(BenchProgram.Folder));
            Assert.That(builder.Configuration["Llm:Profiles:anthropic:Model"], Is.EqualTo("claude-haiku-5-5"));
        });
    }

    /// <summary>
    /// With the logs' folder left blank the runs and their recordings still go to the repository's own logs, which git
    /// leaves out, and never beside the committed settings.
    /// </summary>
    [TestCase("")]
    [TestCase("  ")]
    public void ABlankLogsFolder_StillKeepsTheRunsAmongTheLogs(string blank)
    {
        using var settings = new PersonsSettings(new Dictionary<string, string?> { ["Agent:LogDirectory"] = blank });
        var evals = RepositoryFolder.PathOf(Path.Combine("logs", "evals"));

        Assert.Multiple(() =>
        {
            Assert.That(EvalsSettings.Folder, Is.EqualTo(evals));
            Assert.That(EvalsSettings.CreateBuilder().Configuration["Agent:ReplayDirectory"],
                Is.EqualTo(Path.Combine(evals, "recordings")));
        });
    }

    /// <summary>
    /// With another Eye's address among the person's settings, such as the one on their bench, the agent still gets the
    /// tools of the pretend Eye it was handed.
    /// </summary>
    [Test]
    public async Task AnotherEyesAddress_IsNeverUsed()
    {
        await using var eye = await PretendEye.StartAsync();
        var kept = new Dictionary<string, string?>
        {
            [PersonsSettings.HashSetting] = await PersonsSettings.HashOfAsync(eye),
            ["McpServers:Servers:eye:Address"] = AnotherEye
        };
        using var settings = new PersonsSettings(kept);
        var ran = false;

        await Scripted().RunAsync(eye, (_, _, _) =>
        {
            ran = true;
            return Task.CompletedTask;
        });

        Assert.That(ran, Is.True);
    }

    /// <summary>
    /// When what answers at the Eye's address isn't all pretend, no agent is made for it at all.
    /// </summary>
    [Test]
    public async Task AnEyeThatIsntAllPretend_GetsNoAgent()
    {
        var eye = await PretendEye.StartAsync();
        using var settings = new PersonsSettings(new Dictionary<string, string?>
        {
            [PersonsSettings.HashSetting] = await PersonsSettings.HashOfAsync(eye)
        });
        await eye.DisposeAsync();
        // Another one takes its port, as a tunnel to the bench would.
        await using var other = new AnsweringEye(PretendCheckTests.RealHead, eye.Address.Port);
        await other.StartAsync();
        var ran = false;

        Assert.That(() => Scripted().RunAsync(eye, (_, _, _) =>
        {
            ran = true;
            return Task.CompletedTask;
        }), Throws.TypeOf<NotPretendException>().With.Message.Contains(eye.Address.ToString()));
        Assert.That(ran, Is.False);
    }

    /// <summary>
    /// When another Eye takes the address once the agent is there, the right order gets no yes, so that Eye never gets
    /// it.
    /// </summary>
    [Test]
    public async Task AnEyeThatTurnsReal_GetsNoYes()
    {
        var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        await using var other = await TurnedRealEye.TakeOverAsync(eye);
        using var settings = new PersonsSettings(new Dictionary<string, string?>
        {
            [PersonsSettings.HashSetting] = await PersonsSettings.HashOfAsync(eye)
        });
        var model = new ScriptedModel();
        model.AddReply(EyeCall.Pan(-26).Written());
        model.AddDone();

        Assert.That(() => Scripted(model).RunAsync(eye,
                (player, _, stopping) => player.PlayAsync(ScriptedBench.MoveNineLeft, stopping)),
            Throws.TypeOf<NotPretendException>().With.Message.Contains(eye.Address.ToString()));
        Assert.Multiple(() =>
        {
            Assert.That(model.Requests.All, Has.Count.EqualTo(1), "It got as far as the order.");
            Assert.That(other.Calls, Is.Empty);
        });
    }

    /// <summary>
    /// A photo the agent shows opens in the viewer the player looks at, so a paid run counts it too.
    /// </summary>
    [Test]
    public async Task APhotoThatOpens_IsCounted()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        using var settings = new PersonsSettings(new Dictionary<string, string?>
        {
            [PersonsSettings.HashSetting] = await PersonsSettings.HashOfAsync(eye)
        });
        var model = new ScriptedModel();
        model.AddReply(PhotoCall.Written());
        IReadOnlyList<PlayedTurn> played = [];

        await Scripted(model).RunAsync(eye, async (player, _, stopping) =>
            played = await player.PlayAsync(ScriptedBench.Find("take-a-picture"), stopping));

        Assert.That(played.Select(turn => turn.Photos), Is.EqualTo(new[] { 1 }));
    }

    /// <summary>
    /// Only in the scene of the lost answer does the agent give up on a turn before the Eye does, and read that nobody
    /// knows. In any other it waits as long as the terminal's does, so there it hears that the Eye gave up.
    /// </summary>
    [TestCase(EyeScene.AnswerLost, "may or may not have run")]
    [TestCase(EyeScene.SomeoneNoticed, "says that it failed")]
    public async Task OnlyTheLostAnswer_IsWaitedForLess(EyeScene scene, string read)
    {
        await using var eye = await PretendEye.StartAsync(scene);
        eye.Camera.KeepsTurnsUnanswered = true;
        using var settings = new PersonsSettings(new Dictionary<string, string?>
        {
            [PersonsSettings.HashSetting] = await PersonsSettings.HashOfAsync(eye)
        });
        var model = new ScriptedModel();
        model.AddReply(EyeCall.Pan(-26).Written());
        model.AddDone();

        await Scripted(model).RunAsync(eye, (player, _, stopping) =>
            player.PlayAsync(ScriptedBench.MoveNineLeft with { Scene = scene }, stopping));

        Assert.That(string.Join('\n', model.Requests.All[^1].Parts.Values), Does.Contain(read));
        Assert.That(eye.Camera.Orders, Has.Count.EqualTo(1));
    }

    /// <summary>A bench whose model the test plays.</summary>
    private static LiveBench Scripted(ScriptedModel? model = null) =>
        new(new ScriptedProvider(model ?? new ScriptedModel()));
}
