using System.Diagnostics;

namespace Nagwag.Devices.Drivers.IntegrationTests;

/// <summary>
/// The built tests, started by themselves as a program, tell nobody how they are used, whoever starts them and
/// whatever that person set.
/// </summary>
[Category("Integration")]
public sealed class UsageReportsTests
{
    /// <summary>The test platform's own variable for switching its usage reports off.</summary>
    private const string PlatformOptOut = "TESTINGPLATFORM_TELEMETRY_OPTOUT";

    /// <summary>.NET's variable for the same, which the test platform reads too.</summary>
    private const string DotnetOptOut = "DOTNET_CLI_TELEMETRY_OPTOUT";

    /// <summary>How long the program may take to list its tests on a slow runner.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    private string _folder = "";

    /// <summary>An empty folder for the program's log.</summary>
    [SetUp]
    public void MakeTheFolder() => _folder = Directory.CreateTempSubdirectory("nagwag-runner-log-").FullName;

    /// <summary>The folder goes once the test is done, with the log in it.</summary>
    [TearDown]
    public void RemoveTheFolder() => Directory.Delete(_folder, recursive: true);

    /// <summary>Started with the platform's switch unset, the program sets it before the platform looks.</summary>
    [Test]
    public async Task TheBuiltRunner_SendsNoUsageReports()
    {
        string log = await LogOfTheBuiltRunnerAsync();

        Assert.That(log, Does.Contain($"{PlatformOptOut} environment variable: '1'"));
    }

    /// <summary>The platform's own log of the built program listing its tests, which runs none of them.</summary>
    private async Task<string> LogOfTheBuiltRunnerAsync()
    {
        var start = new ProcessStartInfo(BuiltRunner)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (string argument in new[] { "--list-tests", "--diagnostic", "--diagnostic-output-directory", _folder })
            start.ArgumentList.Add(argument);

        // This process may have the platform's switch set already, and the program must set its own. .NET's switch
        // keeps the program from sending anything when this test fails.
        start.Environment.Remove(PlatformOptOut);
        start.Environment[DotnetOptOut] = "1";

        using var runner = Process.Start(start)!;
        // Both are read while it runs, so it never waits on a full pipe.
        var written = runner.StandardOutput.ReadToEndAsync();
        var errors = runner.StandardError.ReadToEndAsync();
        await WaitForTheEndAsync(runner);

        Assert.That(runner.ExitCode, Is.Zero, $"{await written}{await errors}");
        return await File.ReadAllTextAsync(Directory.GetFiles(_folder).Single());
    }

    /// <summary>Waits for the program to end, and ends it when it takes too long, so nothing is left running.</summary>
    private static async Task WaitForTheEndAsync(Process runner)
    {
        try
        {
            await runner.WaitForExitAsync().WaitAsync(Patience);
        }
        catch (TimeoutException)
        {
            runner.Kill(entireProcessTree: true);
            runner.WaitForExit(Patience);
            throw;
        }
    }

    /// <summary>These tests as a program, built beside their own assembly.</summary>
    private static string BuiltRunner =>
        Path.ChangeExtension(typeof(UsageReportsTests).Assembly.Location, OperatingSystem.IsWindows() ? ".exe" : null);
}
