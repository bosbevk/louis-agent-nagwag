using System.Diagnostics;
using Microsoft.Extensions.Hosting;
using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Testing;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;

/// <summary>
/// The two programs that hold a person's key, each a real process, on user secrets the person damaged by hand. Neither
/// prints a key: it names the file or the setting, says how to mend it and ends, with no model asked.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class DamagedSettingsTests
{
    /// <summary>How each key in the damaged settings ends. None of them was ever a key.</summary>
    private const string MadeUp = "made-up-key";

    /// <summary>Two keys, the first without the quote it starts with.</summary>
    private const string Damaged =
        """
        {
          "Llm:Profiles:anthropic:ApiKey": tru-made-up-key",
          "Some:Other:ApiKey": "second-made-up-key"
        }
        """;

    /// <summary>How long a program may take to start, find the settings damaged and end.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    /// <summary>The evals' program, which a person starts too.</summary>
    private static string Checks => typeof(LiveBench).Assembly.Location;

    /// <summary>The command line ends with the exit code of a run that failed.</summary>
    [Test]
    public async Task TheCommandLine_NamesTheFile_AndPrintsNoKey()
    {
        var written = await RunOnADamagedFileAsync(BenchProgram.Assembly, asked: "", exitCode: 1);

        Assert.That(written, Does.Not.Contain("There is no key"), "the stop speaks alone");
    }

    /// <summary>
    /// The evals' program ends with the exit code of a run that proved nothing, whichever of its jobs reads the
    /// settings first.
    /// </summary>
    [TestCase("evals move-9-degrees-left")]
    [TestCase("typed")]
    [TestCase("judge trial")]
    [TestCase("judge move-too-far-left")]
    [TestCase("replay move-9-degrees-left")]
    public async Task TheEvals_NameTheFile_AndPrintNoKey(string asked)
    {
        var written = await RunOnADamagedFileAsync(Checks, asked, exitCode: 2);

        Assert.That(written, Does.Not.Contain("About to"));
    }

    /// <summary>A key kept under another setting's name is not told by the command line.</summary>
    [TestCase("Thinking")]
    [TestCase("MaxRetries")]
    [TestCase("CacheTtl")]
    public Task TheCommandLine_NamesTheWrongSetting_AndPrintsNoKey(string setting) =>
        RunOnAWrongSettingAsync(BenchProgram.Assembly, asked: "", setting, exitCode: 1);

    /// <summary>Nor is it by the evals' program, whichever of its jobs reads the settings first.</summary>
    [TestCase("evals move-9-degrees-left")]
    [TestCase("typed")]
    [TestCase("judge trial")]
    [TestCase("replay move-9-degrees-left")]
    public async Task TheEvals_NameTheWrongSetting_AndPrintNoKey(string asked)
    {
        var written = await RunOnAWrongSettingAsync(Checks, asked, "Thinking", exitCode: 2);

        Assert.That(written, Does.Not.Contain("About to"));
    }

    /// <summary>
    /// Starts this program on a secrets file that can't be read, and gives back all it wrote. It fails when that lacks
    /// the words that help.
    /// </summary>
    private static async Task<string> RunOnADamagedFileAsync(string assembly, string asked, int exitCode)
    {
        // While these stand, the program looks for a person's secrets in the test's own folder.
        using var settings = new PersonsSettings([]);
        await File.WriteAllTextAsync(settings.SecretsFile, Damaged);

        var written = await RunToItsEndAsync(assembly, asked, exitCode);

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain(settings.SecretsFile));
            Assert.That(written, Does.Contain("Mend or delete it before you run dotnet user-secrets"));
            Assert.That(written, Does.Contain("dotnet user-secrets set \"<the setting>\""));
        });
        return written;
    }

    /// <summary>
    /// Starts this program with one key in its place and another under this setting of the model, and gives back all it
    /// wrote. It fails when that doesn't name the setting, or when a key is in a file the program left.
    /// </summary>
    private static async Task<string> RunOnAWrongSettingAsync(string assembly, string asked, string setting,
        int exitCode)
    {
        var wrong = $"Llm:Profiles:anthropic:{setting}";
        using var settings = new PersonsSettings(new Dictionary<string, string?>
        {
            [PersonsSettings.KeySetting] = "second-made-up-key",
            [wrong] = "sk-Made-Up-Key"
        });

        var written = await RunToItsEndAsync(assembly, asked, exitCode);

        Assert.That(written, Does.Contain($"  {wrong}"));
        string[] left = Directory.Exists(settings.Logs)
            ? Directory.GetFiles(settings.Logs, "*", SearchOption.AllDirectories)
            : [];
        foreach (var file in left)
            Assert.That(await File.ReadAllTextAsync(file), Does.Not.Contain(MadeUp).IgnoreCase, file);
        return written;
    }

    /// <summary>
    /// Starts this program and gives back all it wrote. It fails when a key or a stack trace is in that, or when the
    /// program doesn't end by itself with this code.
    /// </summary>
    private static async Task<string> RunToItsEndAsync(string assembly, string asked, int exitCode)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            RedirectStandardError = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            WorkingDirectory = BenchProgram.Folder
        };
        start.ArgumentList.Add(assembly);
        foreach (var word in asked.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            start.ArgumentList.Add(word);
        // .NET reads user secrets only in Development.
        start.Environment["DOTNET_ENVIRONMENT"] = Environments.Development;
        // A start clears old events away, and never may that be the person's own.
        start.Environment["KeptPhotos__Folder"] = Path.Combine(Path.GetTempPath(), "nagwag-no-events");

        using var program = Process.Start(start)!;
        program.StandardInput.Close();
        var errors = program.StandardError.ReadToEndAsync();
        var output = program.StandardOutput.ReadToEndAsync();
        await WaitForTheEndAsync(program);

        var written = $"{await output}{await errors}";
        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Not.Contain(MadeUp).IgnoreCase);
            Assert.That(written, Does.Not.Contain("   at "), "a stack trace");
            Assert.That(program.ExitCode, Is.EqualTo(exitCode));
        });
        return written;
    }

    /// <summary>Waits until the program ended by itself, and leaves none behind when it doesn't.</summary>
    private static async Task WaitForTheEndAsync(Process program)
    {
        using var patience = new CancellationTokenSource(Patience);
        try
        {
            await program.WaitForExitAsync(patience.Token);
        }
        catch (OperationCanceledException)
        {
            program.Kill(entireProcessTree: true);
            Assert.Fail($"The program was still running after {Patience}.");
        }
    }
}
