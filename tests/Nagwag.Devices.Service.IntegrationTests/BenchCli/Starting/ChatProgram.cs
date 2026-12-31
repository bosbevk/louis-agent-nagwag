using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Bench.Testing;
using Nagwag.Bench.Testing.Eye;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;

/// <summary>
/// The bench's command line as a test starts it: a real process, in a folder of the test's own, that reads nobody's
/// secrets and asks no model.
/// </summary>
internal sealed class ChatProgram : IDisposable
{
    /// <summary>Stands in for a person's key where the program has to get past looking for one.</summary>
    public const string StandInKey = "no-real-key";

    /// <summary>The setting a person keeps their key in, as a variable of the process.</summary>
    public const string KeyVariable = "Llm__Profiles__anthropic__ApiKey";

    /// <summary>The Eye's address as a variable of the process.</summary>
    public const string EyeAddressVariable = "McpServers__Servers__eye__Address";

    /// <summary>What the chat writes each time it waits for a question.</summary>
    public const string Prompt = "You: ";

    /// <summary>The settings a machine may hold for a real run, by how their variables start.</summary>
    private static readonly string[] SettingPrefixes =
    [
        "Agent__", "Llm__", "McpServers__", "Pictures__", "EyePhotos__", "EyeHealth__", "EventPhotos__",
        "ChatLines__", "Awake__", "PictureReading__", "EyeWithMotors__", "EyeWithoutMotors__", "EyeParts__",
        "EyeLine__", "ModelPictures__", "ModelWarmth__", "ModelServers__", "Agents__", "KeptPhotos__",
        "ModelScenes__", "Scenes__", "WarnAtOnce__"
    ];

    /// <summary>How long the program may take to start, find what is missing and end.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    /// <summary>The test's own folder, with the program's photos and logs in it.</summary>
    public string Folder { get; } = Directory.CreateTempSubdirectory("bench-start-").FullName;

    /// <summary>The settings the program is committed with.</summary>
    public static IConfiguration Committed { get; } =
        new ConfigurationBuilder().AddJsonFile(BenchProgram.PathOf("appsettings.json")).Build();

    /// <summary>The folder goes, with any logs in it.</summary>
    public void Dispose() => Directory.Delete(Folder, recursive: true);

    /// <summary>All that is in the program's log by now, which it may still have open.</summary>
    public string ReadLog()
    {
        var logs = Path.Combine(Folder, "logs");
        if (!Directory.Exists(logs)) return "";

        return string.Concat(Directory.GetFiles(logs, "*.log", SearchOption.AllDirectories).Select(path =>
        {
            using var file = new StreamReader(
                new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
            return file.ReadToEnd();
        }));
    }

    /// <summary>The hash a person would accept for the tools of this kind that the Eye running now lists.</summary>
    public static Task<string> HashOfAsync(bool hasNoMotors, EyeParts? parts = null) =>
        PretendEye.HashOfAsync(BenchComposition.FindAddressToAsk(Committed)!,
            EyeTools.FindNames(Committed, hasNoMotors, parts));

    /// <summary>
    /// The program started from its own folder with nothing at the Eye's address, nothing at the model's and no key,
    /// away from the person's own secrets and photos, with none of the settings this machine may hold for a real run,
    /// and with no photo going to a model.
    /// </summary>
    public ProcessStartInfo Prepare()
    {
        var start = new ProcessStartInfo("dotnet")
        {
            RedirectStandardError = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            WorkingDirectory = BenchProgram.Folder
        };
        start.ArgumentList.Add(BenchProgram.Assembly);

        var inherited = start.Environment.Keys
            .Where(key => SettingPrefixes.Any(prefix => key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        foreach (var key in inherited)
            start.Environment.Remove(key);

        var nowhere = $"http://127.0.0.1:{FreePort()}/mcp";
        start.Environment["DOTNET_ENVIRONMENT"] = "Production";
        // The photos go to the test's own folder too, never to the person's.
        start.Environment["LOCALAPPDATA"] = Path.Combine(Folder, "data");
        // The person's user secrets are read in every environment, so the program looks for them there too.
        start.Environment["APPDATA"] = Path.Combine(Folder, "roaming");
        // Nor is anything of the person's own kept events ever cleared away by a test.
        start.Environment["KeptPhotos__Folder"] = Path.Combine(Folder, "events");
        start.Environment["Agent__LogDirectory"] = Path.Combine(Folder, "logs");
        // The exchange rates' address and the model's are the closed one too, so the program asks nothing of the
        // network, not even when a line gets through that shouldn't.
        start.Environment["Agent__RatesUrl"] = nowhere;
        start.Environment["Llm__Profiles__anthropic__Endpoint"] = nowhere;
        // A person's own model may really run at the address this one is committed with.
        start.Environment["Llm__Profiles__gemma__Endpoint"] = nowhere;
        start.Environment[EyeAddressVariable] = nowhere;
        // With nothing at that address the program would open a line to the Eye on the bench with the person's ssh.
        start.Environment["EyeLine__Host"] = "";
        // Both are on as committed. Here no photo goes to a model and none is woken unless a test asks for it.
        start.Environment["Pictures__GoToTheAi"] = "false";
        start.Environment["Pictures__LookByThemselves"] = "false";
        // Every part, so these programs open on the whole list of tools. A test that means one part to be missing
        // says so among its own settings.
        foreach (var (setting, value) in EyeParts.EveryPartSettings)
            start.Environment[setting.Replace(":", "__")] = value;
        return start;
    }

    /// <summary>
    /// The program with a key, at the address it is committed with, where the pretend Eye answers, and with these
    /// settings of the person's, each by its name.
    /// </summary>
    public ProcessStartInfo PrepareForTheEye(params IReadOnlyList<(string Setting, string Value)> settings)
    {
        var start = Prepare();
        start.Environment[KeyVariable] = StandInKey;
        start.Environment.Remove(EyeAddressVariable);
        foreach (var (setting, value) in settings)
            start.Environment[setting.Replace(":", "__")] = value;
        return start;
    }

    /// <summary>The built program and its prices, copied to this folder, where a published one has its files.</summary>
    public static string CopyTheProgram(string folder)
    {
        var built = Path.GetDirectoryName(BenchProgram.Assembly)!;
        foreach (var file in Directory.GetFiles(built, "*", SearchOption.AllDirectories))
        {
            var copied = Path.Combine(folder, Path.GetRelativePath(built, file));
            Directory.CreateDirectory(Path.GetDirectoryName(copied)!);
            File.Copy(file, copied);
        }

        File.Copy(BenchProgram.PathOf("prices.json"), Path.Combine(folder, "prices.json"));
        return folder;
    }

    /// <summary>
    /// Has this start run a copy with its settings and no list of shipped Eyes, so only a person's own yes counts. The
    /// project file beside it has it run as one from source, which shows the framework's lines on its screen.
    /// </summary>
    public ProcessStartInfo FromACopyWithNoList(ProcessStartInfo start)
    {
        var copy = CopyTheProgram(Path.Combine(Folder, "no-list"));
        File.Copy(BenchProgram.PathOf("appsettings.json"), Path.Combine(copy, "appsettings.json"), overwrite: true);
        File.WriteAllText(Path.Combine(copy, "Nagwag.Bench.Cli.csproj"), "");
        start.ArgumentList[0] = Path.Combine(copy, Path.GetFileName(BenchProgram.Assembly));
        start.WorkingDirectory = copy;
        return start;
    }

    /// <summary>Runs the program until it stops because something is missing, and gives back all it wrote.</summary>
    public static Task<string> RunToItsStopAsync(ProcessStartInfo start) => RunToItsEndAsync(start, exitCode: 1);

    /// <summary>
    /// Runs the program until it ends by itself, holds that it ended with this code and without a stack trace, and
    /// gives back all it wrote. Its input closes once it asked for a question and this was done, or at once with
    /// nothing to do.
    /// </summary>
    public static async Task<string> RunToItsEndAsync(ProcessStartInfo start, int exitCode,
        Func<TextWriter, Task>? onceItAsks = null)
    {
        using var program = Process.Start(start)!;
        var errors = program.StandardError.ReadToEndAsync();
        var output = "";

        using var patience = new CancellationTokenSource(Patience);
        try
        {
            if (onceItAsks is not null)
            {
                output = await ReadToThePromptAsync(program.StandardOutput, patience.Token);
                // A program that never asked has ended, or is ending. What it wrote and its exit code say why.
                if (output.EndsWith(Prompt, StringComparison.Ordinal))
                    await onceItAsks(program.StandardInput);
            }

            program.StandardInput.Close();
            output += await program.StandardOutput.ReadToEndAsync(patience.Token);
            await program.WaitForExitAsync(patience.Token);
        }
        catch (OperationCanceledException)
        {
            Assert.Fail($"The program was still running after {Patience}.");
        }
        finally
        {
            if (!program.HasExited)
                program.Kill(entireProcessTree: true);
        }

        var written = $"{output}{await errors}";
        Assert.Multiple(() =>
        {
            Assert.That(program.ExitCode, Is.EqualTo(exitCode), written);
            Assert.That(written, Does.Not.Contain("Unhandled exception"));
            Assert.That(written, Does.Not.Contain("   at "));
        });
        return written;
    }

    /// <summary>All the program wrote up to where it waits for a question, or all of it when it never asks.</summary>
    private static async Task<string> ReadToThePromptAsync(TextReader output, CancellationToken cancellationToken)
    {
        var read = new StringBuilder();
        var next = new char[1];
        while (!read.ToString().EndsWith(Prompt, StringComparison.Ordinal) &&
               await output.ReadAsync(next, cancellationToken) > 0)
            read.Append(next);
        return read.ToString();
    }

    /// <summary>A port on this machine that nothing listens on: one the system handed out and got back.</summary>
    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
