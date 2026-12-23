using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Evals.Stops;
using Nagwag.Bench.Cli.Opening;
using Nagwag.Bench.Testing;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Opening;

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
    /// What an Eye says when all but its head is pretend. Nothing watches how that head does, so only its absence from
    /// the pretend parts tells it is real.
    /// </summary>
    private const string RealHealth = """
        {"state":"watching","readiness":"ready",
        "parts":[{"part":"speaker","condition":"ok","reason":null},
        {"part":"head_position","condition":"not_monitored","reason":"no_driver"}],
        "heldWork":null,"monitoring":[],"pretendParts":["camera_module","radar","heat_sensor","thermal_sensor",
        "infrared_lights","speaker","board_link"]}
        """;

    /// <summary>
    /// What an Eye says when a part that has no pretend one, and so is never listed as pretend, has a real one working
    /// in it.
    /// </summary>
    private const string RealMicrophones = """
        {"state":"watching","readiness":"ready",
        "parts":[{"part":"speaker","condition":"ok","reason":null},
        {"part":"servo_supply","condition":"not_monitored","reason":"no_driver"},
        {"part":"microphones","condition":"ok","reason":null}],
        "heldWork":null,"monitoring":[],"pretendParts":["camera_module","head_position","radar","heat_sensor",
        "thermal_sensor","infrared_lights","speaker","board_link"]}
        """;

    /// <summary>The same with a real supply for its motors, one that is failing.</summary>
    private const string RealSupply = """
        {"state":"watching","readiness":"ready",
        "parts":[{"part":"speaker","condition":"ok","reason":null},
        {"part":"servo_supply","condition":"unavailable","reason":"not_checked_yet"}],
        "heldWork":null,"monitoring":[],"pretendParts":["camera_module","head_position","radar","heat_sensor",
        "thermal_sensor","infrared_lights","speaker","board_link"]}
        """;

    /// <summary>What says nothing of its parts at all, which proves none of them pretend.</summary>
    private const string EmptyHealth = """
        {"state":"watching","readiness":"ready","parts":[],"heldWork":null,"monitoring":[],"pretendParts":[]}
        """;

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
            Assert.That(LiveBench.CreateBuilder().Configuration[PersonsSettings.KeySetting],
                Is.EqualTo(PersonsSettings.StandInKey));
            Assert.That(new LiveBench().FindWhatIsMissing(), Is.Null);
        }

        using (var _ = new PersonsSettings([]))
            Assert.That(new LiveBench().FindWhatIsMissing(), Does.Contain(PersonsSettings.KeySetting));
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
                Assert.That(LiveBench.CreateBuilder().Configuration["Llm:Profiles:anthropic:Model"],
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

        var builder = LiveBench.CreateBuilder();

        Assert.Multiple(() =>
        {
            Assert.That(builder.Environment.ContentRootPath.TrimEnd(Path.DirectorySeparatorChar),
                Is.EqualTo(BenchProgram.Folder));
            Assert.That(builder.Configuration["Llm:Profiles:anthropic:Model"], Is.EqualTo("claude-haiku-5-5"));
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
    /// When what answers at the Eye's address isn't all pretend, or doesn't say, no agent is made for it at all.
    /// </summary>
    [TestCase(RealHealth)]
    [TestCase(RealMicrophones)]
    [TestCase(RealSupply)]
    [TestCase(EmptyHealth)]
    public async Task AnEyeThatIsntAllPretend_GetsNoAgent(string health)
    {
        var eye = await PretendEye.StartAsync();
        using var settings = new PersonsSettings(new Dictionary<string, string?>
        {
            [PersonsSettings.HashSetting] = await PersonsSettings.HashOfAsync(eye)
        });
        await eye.DisposeAsync();
        // Another one takes its port, as a tunnel to the bench would.
        await using var other = new AnsweringEye(health, eye.Address.Port);
        await other.StartAsync();
        var read = await EyeHealthReader.ReadAsync(eye.Address);
        Assert.That(read.Health, Is.Not.Null, read.Line);
        var ran = false;

        Assert.That(() => Scripted().RunAsync(eye, (_, _, _) =>
        {
            ran = true;
            return Task.CompletedTask;
        }), Throws.TypeOf<NotPretendException>().With.Message.Contains(eye.Address.ToString()));
        Assert.That(ran, Is.False);
    }

    /// <summary>A bench whose model the test plays.</summary>
    private static LiveBench Scripted() => new(new ScriptedProvider(new ScriptedModel()));
}
