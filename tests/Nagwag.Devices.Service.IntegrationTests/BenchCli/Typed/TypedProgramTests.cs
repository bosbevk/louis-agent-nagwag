using Nagwag.Bench.Checks.Typed;
using Nagwag.Bench.Testing;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Typed;

/// <summary>
/// The real command line is started with the Eye it is handed, whatever the terminal still holds, and with a folder of
/// its own for its files.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class TypedProgramTests
{
    /// <summary>The Eye it is handed.</summary>
    private static readonly Uri Eye = new("http://127.0.0.1:5100/mcp");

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
            var start = TypedProgram.Prepare(Eye, "a-folder");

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
    /// only in Development, and its own files go where they are thrown away.
    /// </summary>
    [Test]
    public void TheProgram_IsStartedAsAPersonStartsIt_ButWithAFolderOfItsOwn()
    {
        var start = TypedProgram.Prepare(Eye, "a-folder");

        Assert.Multiple(() =>
        {
            Assert.That(start.ArgumentList, Is.EqualTo(new[] { BenchProgram.Assembly }));
            Assert.That(start.WorkingDirectory, Is.EqualTo(BenchProgram.Folder));
            Assert.That(start.Environment["DOTNET_ENVIRONMENT"], Is.EqualTo("Development"));
            Assert.That(start.Environment["LOCALAPPDATA"], Is.EqualTo("a-folder"));
        });
    }
}
