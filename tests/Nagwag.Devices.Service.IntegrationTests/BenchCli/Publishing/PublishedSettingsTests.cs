using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Nagwag.Testing;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Publishing;

/// <summary>
/// The script that publishes the five shortcuts, run on made-up folders with a pretend <c>dotnet</c>, so nothing is
/// built and no folder of the person's is touched.
/// </summary>
[Category("Integration")]
[Platform("Win")]
public sealed class PublishedSettingsTests
{
    private const string Kept = "KeptPhotos:Folder";

    /// <summary>
    /// Stands in for the publish, which lays the new settings beside the program, and ends with this exit code.
    /// </summary>
    private const string PretendPublish = """
        function dotnet {{ Copy-Item '{0}' '{1}' -Force; Set-Content (Join-Path '{1}' 'louis-agent Eye.exe') ''
        $global:LASTEXITCODE = {2} }}
        & '{3}' -To '{1}' -Icons '{1}' -Desktop '{4}'
        """;

    private string _folder = "";

    /// <summary>A program folder and a desktop of the test's own.</summary>
    [SetUp]
    public void MakeFolders()
    {
        _folder = Directory.CreateTempSubdirectory("published-").FullName;
        Directory.CreateDirectory(Path.Combine(_folder, "program"));
        Directory.CreateDirectory(Path.Combine(_folder, "desktop"));
    }

    /// <summary>Takes them away again.</summary>
    [TearDown]
    public void RemoveFolders() => Directory.Delete(_folder, recursive: true);

    /// <summary>
    /// The folder somebody set for the kept photos stays set, also after a publish that failed, and all else is new.
    /// </summary>
    [TestCase(0)]
    [TestCase(1)]
    public async Task AFolderSetByHand_StaysSet(int exitCode)
    {
        const string mine = """D:\My "$1" photos\Zoë's events""";
        var written = JsonSerializer.Serialize(mine);
        Write($$"""{ "KeptPhotos": { "Folder": {{written}}, "Days": 99 } }""");

        var ended = await PublishAsync(exitCode);

        var settings = Read();
        Assert.That((ended, settings[Kept], settings["KeptPhotos:Days"]), Is.EqualTo((exitCode, mine, "7")));
    }

    /// <summary>
    /// Keeping only people, cars and animals stays on once somebody set it, with a folder of their own or without, and
    /// also after a publish that failed.
    /// </summary>
    [Test]
    public async Task OnlyPeopleCarsAnimals_StaysOn([Values("", "D:/photos")] string folder,
        [Values(0, 1)] int exitCode)
    {
        Write($$"""{ "KeptPhotos": { "Folder": "{{folder}}", "OnlyPeopleCarsAnimals": true } }""");

        var ended = await PublishAsync(exitCode);

        var settings = Read();
        Assert.That((ended, settings[Kept], settings["KeptPhotos:OnlyPeopleCarsAnimals"]),
            Is.EqualTo((exitCode, folder, "True")));
    }

    /// <summary>With nothing set by hand, and for a first publish, the settings are as they came.</summary>
    [TestCase(null)]
    [TestCase("""{ "KeptPhotos": { "Folder": "" } }""")]
    [TestCase("{ }")]
    public async Task WithNothingSetByHand_TheNewSettingsStand(string? before)
    {
        if (before is not null) Write(before);

        Assert.That(await PublishAsync(exitCode: 0), Is.Zero);

        Assert.That(await File.ReadAllTextAsync(SettingsPath),
            Is.EqualTo(await File.ReadAllTextAsync(PathOf("appsettings.json"))));
    }

    /// <summary>Settings nobody can read stop it before anything is changed.</summary>
    [Test]
    public async Task SettingsThatCannotBeRead_ChangeNothing()
    {
        Write("{ broken");

        Assert.That(await PublishAsync(exitCode: 0), Is.Not.Zero);

        Assert.That(await File.ReadAllTextAsync(SettingsPath), Is.EqualTo("{ broken"));
    }

    /// <summary>One of the program's committed files.</summary>
    private static string PathOf(string file) => RepositoryFolder.PathOf(Path.Combine("src", "Nagwag.Bench.Cli", file));

    private string SettingsPath => Path.Combine(_folder, "program", "appsettings.json");

    private void Write(string settings) => File.WriteAllText(SettingsPath, settings);

    private IConfigurationRoot Read() => new ConfigurationBuilder().AddJsonFile(SettingsPath).Build();

    /// <summary>Runs the real script, and gives its exit code.</summary>
    private async Task<int> PublishAsync(int exitCode)
    {
        var command = string.Format(CultureInfo.InvariantCulture, PretendPublish,
            PathOf("*.json"), Path.Combine(_folder, "program"), exitCode,
            PathOf("publish-the-five-icons.ps1"), Path.Combine(_folder, "desktop"));
        var start = new ProcessStartInfo("pwsh", ["-NoProfile", "-NonInteractive", "-Command", command])
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        using var script = Process.Start(start)!;
        using var patience = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var said = script.StandardOutput.ReadToEndAsync(patience.Token);
        var wrong = script.StandardError.ReadToEndAsync(patience.Token);
        await script.WaitForExitAsync(patience.Token);
        TestContext.Out.WriteLine(await said + await wrong);
        return script.ExitCode;
    }
}
