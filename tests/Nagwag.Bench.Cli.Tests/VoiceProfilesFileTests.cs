using Microsoft.Extensions.Configuration;

namespace Nagwag.Bench.Cli.Tests;

/// <summary>
/// .NET's own settings reader refuses a file that lists one voice twice, in any mix of capitals, so no code of ours
/// has to look for it.
/// </summary>
public sealed class VoiceProfilesFileTests
{
    private string _folder = null!;

    /// <summary>A temporary folder for the settings file, taken away after each test.</summary>
    [SetUp]
    public void MakeTheFolder() => _folder = Directory.CreateTempSubdirectory("nagwag-voices-").FullName;

    /// <summary>Takes the settings file away again.</summary>
    [TearDown]
    public void DeleteTheFolder() => Directory.Delete(_folder, recursive: true);

    /// <summary>One voice listed twice stops the settings from loading, and the reason names it.</summary>
    [Test]
    public void OneVoiceListedTwice_StopsTheSettings_AndIsNamed()
    {
        var file = WriteSettings("luke", "Luke");

        Assert.That(() => Load(file), Throws.TypeOf<InvalidDataException>()
            .With.InnerException.Message.Contain("Voice:Profiles:Luke:"));
    }

    /// <summary>Two voices with names of their own load.</summary>
    [Test]
    public void TwoVoices_Load()
    {
        var file = WriteSettings("luke", "leah");

        var names = Load(file).GetSection("Voice:Profiles").GetChildren().Select(profile => profile.Key);

        Assert.That(names, Is.EquivalentTo(new[] { "luke", "leah" }));
    }

    /// <summary>The settings in this file, read the way the program reads its own.</summary>
    private static IConfigurationRoot Load(string file) => new ConfigurationBuilder().AddJsonFile(file).Build();

    /// <summary>Writes a settings file that lists two voices by these names, and gives its full path.</summary>
    private string WriteSettings(string first, string second)
    {
        var file = Path.Combine(_folder, "appsettings.json");
        File.WriteAllText(file, $$"""
                                  {
                                    "Voice": {
                                      "Profiles": {
                                        "{{first}}": { "Provider": "pretend", "Language": "english" },
                                        "{{second}}": { "Provider": "pretend", "Language": "english" }
                                      }
                                    }
                                  }
                                  """);
        return file;
    }
}
