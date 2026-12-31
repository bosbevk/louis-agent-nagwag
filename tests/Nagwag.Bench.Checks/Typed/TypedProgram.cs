using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using LouisAgent.Core.Mcp;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Nagwag.Bench.Checks.Typed.Screen;
using Nagwag.Bench.Cli;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Bench.Cli.Starting.Switches;
using Nagwag.Bench.Testing;

namespace Nagwag.Bench.Checks.Typed;

/// <summary>
/// The bench's real command line, started for one chat with one pretend Eye. Letting it go ends that program and no
/// other, or says that it couldn't.
/// </summary>
public sealed class TypedProgram : IAsyncDisposable
{
    /// <summary>What a person types to leave the chat.</summary>
    private const string Exit = "exit";

    /// <summary>How long the program may take to leave, or to be gone.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Stands in for the folder where the person's own programs keep their files, so this one never clears a photo
    /// they still look at.
    /// </summary>
    private readonly string _data = Directory.CreateTempSubdirectory("nagwag-typed-").FullName;

    private readonly ConcurrentQueue<string> _notes = [];
    private readonly Process _program;
    private readonly Action<Process> _kill;
    private readonly Action<int> _tellStillRuns;

    /// <summary>Starts it.</summary>
    private TypedProgram(Uri eye, Action<Process> kill, Action<int> tellStillRuns)
    {
        _kill = kill;
        _tellStillRuns = tellStillRuns;
        _program = new Process { StartInfo = Prepare(eye, _data) };
        // Read as it comes, or the program would wait for ever once this pipe is full.
        _program.ErrorDataReceived += (_, written) => Keep(written.Data);
        _program.Start();
        _program.BeginErrorReadLine();
        Screen = new ScreenReader(_program.StandardOutput);
    }

    /// <summary>What a person reads the chat from.</summary>
    public ScreenReader Screen { get; }

    /// <summary>What it wrote beside the chat so far, its log among it.</summary>
    public IReadOnlyList<string> Notes => [.. _notes];

    /// <summary>Starts it on the Eye at this address, which must have been found pretend already.</summary>
    /// <param name="eye">Where the Eye answers.</param>
    /// <param name="kill">Ends the program when it doesn't leave by itself.</param>
    /// <param name="tellStillRuns">Given the process id of a program that lives on after that.</param>
    public static TypedProgram Start(Uri eye, Action<Process> kill, Action<int> tellStillRuns) =>
        new(eye, kill, tellStillRuns);

    /// <summary>
    /// How the program is started: as a person starts it, in its own folder and on their own settings, but always with
    /// the Eye at this address, with its photos in this folder in place of theirs, with none that opens by itself or
    /// goes to the AI, and with nothing that wakes the AI.
    /// </summary>
    public static ProcessStartInfo Prepare(Uri eye, string personsData)
    {
        var start = new ProcessStartInfo("dotnet", [BenchProgram.Assembly])
        {
            RedirectStandardError = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            WorkingDirectory = BenchProgram.Folder
        };

        var address = McpServersOptions.KeyOf(BenchComposition.Eye, nameof(McpServerOptions.Address));
        Force(start, address, eye.ToString());
        // The person's key is among their user secrets, which .NET reads only in Development.
        Force(start, "DOTNET_ENVIRONMENT", Environments.Development);
        Force(start, "LOCALAPPDATA", personsData);
        // Each start clears away kept events that are too old, so it never looks at the person's own.
        Force(start, "KeptPhotos:Folder", Path.Combine(personsData, "events"));
        // A photo that opened by itself would be a window on the person's screen, and a call at the Eye no line typed.
        Force(start, EventPhotoSwitch.Setting, "false");
        // No line of its own to the person's Eye: the lines typed go to the address above and nowhere else.
        Force(start, "EyeLine:Host", "");
        // Both are on unless somebody says no, and no line typed asks for a photo to leave or for a turn to be paid.
        Force(start, PictureConsent.Setting, "false");
        Force(start, LookSwitch.Setting, "false");
        // Every part, so the lines typed meet the same tools whatever the person's own Eye has.
        foreach (var (setting, value) in EyeParts.EveryPartSettings)
            Force(start, setting, value!);
        return start;
    }

    /// <summary>
    /// Types this line and presses Enter. A program that is gone hears nothing, and the next look at its screen says
    /// that it ended.
    /// </summary>
    public async Task TypeAsync(string line)
    {
        try
        {
            await _program.StandardInput.WriteLineAsync(line);
            await _program.StandardInput.FlushAsync();
        }
        catch (IOException)
        {
            // Its end of the pipe is closed, so it is ending or gone.
        }
    }

    /// <summary>Leaves the chat as a person does, and gives the program a moment to end by itself.</summary>
    public async Task LeaveAsync()
    {
        await TypeAsync(Exit);
        await WaitUntilGoneAsync();
    }

    /// <summary>
    /// Ends the program if it still runs, and gives it a moment to be gone and all it wrote a moment to be read.
    /// </summary>
    public async Task EndAsync()
    {
        try
        {
            // This program alone, never what it may have opened for the person.
            if (!_program.HasExited) _kill(_program);
        }
        catch (Exception refused) when (refused is Win32Exception or InvalidOperationException)
        {
            // The system won't end it, or it ended by itself just now. Which of the two shows after the wait.
        }

        await WaitUntilGoneAsync();
    }

    /// <summary>Ends the program, and says so when it lives on. Its photos go with it.</summary>
    public async ValueTask DisposeAsync()
    {
        await EndAsync();
        if (!_program.HasExited) _tellStillRuns(_program.Id);
        _program.Dispose();
        DeleteTheData();
    }

    /// <summary>Takes its photos away, unless something still holds one.</summary>
    private void DeleteTheData()
    {
        try
        {
            Directory.Delete(_data, recursive: true);
        }
        catch (Exception held) when (held is IOException or UnauthorizedAccessException)
        {
            // A program that lives on, or a viewer it opened, has one. It stands among the temporary files.
        }
    }

    /// <summary>
    /// Sets this for the started program alone, in place of every variable that .NET would read as the same setting:
    /// with a colon or with two underscores between its parts, in any case.
    /// </summary>
    private static void Force(ProcessStartInfo start, string setting, string value)
    {
        List<string> held =
        [
            .. start.Environment.Keys.Where(name => name.Replace("__", ConfigurationPath.KeyDelimiter)
                .Equals(setting, StringComparison.OrdinalIgnoreCase))
        ];
        foreach (var name in held)
            start.Environment.Remove(name);
        start.Environment[setting.Replace(ConfigurationPath.KeyDelimiter, "__")] = value;
    }

    /// <summary>Waits a moment for the program to be gone, and leaves it at that when it isn't.</summary>
    private async Task WaitUntilGoneAsync()
    {
        using var patience = new CancellationTokenSource(Patience);
        try
        {
            await _program.WaitForExitAsync(patience.Token);
        }
        catch (OperationCanceledException)
        {
            // Whoever leaves the chat ends the program next, and whoever lets it go says when it lives on.
        }
    }

    /// <summary>Keeps a line it wrote beside the chat.</summary>
    private void Keep(string? note)
    {
        if (note is not null) _notes.Enqueue(note);
    }
}
