using Nagwag.Bench.Checks.Typed;
using Nagwag.Bench.Testing;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Typed;

/// <summary>
/// The real command line is started with the Eye it is handed, whatever the terminal still holds, and otherwise just as
/// a person starts it.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class TypedProgramTests
{
    /// <summary>The Eye it is handed.</summary>
    private static readonly Uri Eye = new("http://127.0.0.1:5100/mcp");

    /// <summary>Where it is told that the person's programs keep their files. No test here starts it.</summary>
    private static readonly string PersonsData = Path.Combine(Path.GetTempPath(), "a-persons-files");

    /// <summary>
    /// .NET reads a setting from a variable with two underscores or with a colon between its parts, in any case. An
    /// Eye's address written in any of these ways is gone, and only the one it was handed is left.
    /// </summary>
    [TestCase("McpServers__Servers__eye__Address")]
    [TestCase("McpServers:Servers:eye:Address")]
    [TestCase("MCPSERVERS__SERVERS__EYE__ADDRESS")]
    [TestCase("mcpservers:servers:eye:address")]
    [TestCase("McpServers__Servers:eye__Address")]
    public void AnotherEyesAddress_IsTakenOut(string name)
    {
        Environment.SetEnvironmentVariable(name, "http://127.0.0.1:1/mcp");
        try
        {
            var start = TypedProgram.Prepare(Eye, PersonsData);

            const string setting = "McpServers:Servers:eye:Address";
            var addresses = start.Environment.Where(kept =>
                kept.Key.Replace("__", ":").Equals(setting, StringComparison.OrdinalIgnoreCase));
            Assert.That(addresses.Select(kept => kept.Value), Is.EqualTo(new[] { Eye.ToString() }));
        }
        finally
        {
            Environment.SetEnvironmentVariable(name, null);
        }
    }

    /// <summary>
    /// It is the built program, started in the folder that holds its settings. The user secrets with the key are read
    /// only in Development, and that, the Eye's address, its parts, where its photos go, the three picture switches off
    /// and that it opens no line of its own are all that differs from the terminal it is started in.
    /// </summary>
    [Test]
    public void TheProgram_IsStartedAsAPersonStartsIt()
    {
        var start = TypedProgram.Prepare(Eye, PersonsData);

        var changed = start.Environment
            .Where(set => set.Value != Environment.GetEnvironmentVariable(set.Key))
            .Select(set => (set.Key, set.Value));
        Assert.Multiple(() =>
        {
            Assert.That(start.ArgumentList, Is.EqualTo(new[] { BenchProgram.Assembly }));
            Assert.That(start.WorkingDirectory, Is.EqualTo(BenchProgram.Folder));
            Assert.That(start.Environment["DOTNET_ENVIRONMENT"], Is.EqualTo("Development"));
            Assert.That(start.Environment["LOCALAPPDATA"], Is.EqualTo(PersonsData), "never the person's own photos");
            Assert.That(start.Environment["EyeLine__Host"], Is.Empty, "never a line to the person's own Eye");
            Assert.That(changed, Is.SubsetOf(new[]
            {
                ("DOTNET_ENVIRONMENT", "Development"),
                ("LOCALAPPDATA", PersonsData),
                ("KeptPhotos__Folder", Path.Combine(PersonsData, "events")),
                ("McpServers__Servers__eye__Address", Eye.ToString()),
                ("Pictures__OpenByThemselves", "false"),
                ("EyeLine__Host", ""),
                ("Pictures__GoToTheAi", "false"),
                ("Pictures__LookByThemselves", "false"),
                ("EyeParts__MotionSensor", "true"),
                ("EyeParts__Radar", "true"),
                ("EyeParts__HeatCamera", "true"),
                ("EyeParts__Speaker", "true")
            }));
        });
    }

    /// <summary>
    /// A photo that opened by itself in the middle of a run would be a window nobody asked for, and a call at the Eye
    /// that no line typed. One that went to the AI, or an AI that woke, would cost money nobody agreed to. So all three
    /// switches are off there, whatever the person's own settings say.
    /// </summary>
    [TestCase("Pictures__OpenByThemselves")]
    [TestCase("pictures:openbythemselves")]
    [TestCase("Pictures__GoToTheAi")]
    [TestCase("pictures:lookbythemselves")]
    public void ATypedRun_ForcesTheSwitchOff(string name)
    {
        Environment.SetEnvironmentVariable(name, "true");
        try
        {
            var start = TypedProgram.Prepare(Eye, PersonsData);

            var switches = start.Environment.Where(kept =>
                kept.Key.Replace("__", ":").Equals(name.Replace("__", ":"), StringComparison.OrdinalIgnoreCase));
            Assert.That(switches.Select(kept => kept.Value), Is.EqualTo(new[] { "false" }));
        }
        finally
        {
            Environment.SetEnvironmentVariable(name, null);
        }
    }
}
