using Nagwag.Packs.Watch.Speaking.Voices.Piper;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles.Settings;

namespace Nagwag.Packs.Watch.Tests.Speaking.Voices.Piper;

/// <summary>
/// One of Piper's voices is only there with both its files, and the second has to say how it sounds and how many
/// speakers it has. Anything less is no voice, never an error.
/// </summary>
public class PiperModelFilesTests
{
    private const string Voice = "af_ZA-google-medium";

    private PiperFolder _folder = null!;

    /// <summary>A folder with nothing in it but the program.</summary>
    [SetUp]
    public void MakeTheFolder() => _folder = new PiperFolder();

    /// <summary>Takes the folder away.</summary>
    [TearDown]
    public void TakeTheFolderAway() => _folder.Dispose();

    /// <summary>With both files there, its rate and its speakers are what its own file says.</summary>
    [Test]
    public void AVoiceWithBothFiles_IsFound()
    {
        _folder.AddVoice(Voice);

        Assert.That(PiperModelFiles.Find(_folder.Options, Voice), Is.EqualTo(new InstalledVoice(22_050, 9)));
    }

    /// <summary>With either file gone it isn't there.</summary>
    [TestCase(".onnx")]
    [TestCase(".onnx.json")]
    public void AVoiceWithAFileMissing_IsNotFound(string ending)
    {
        _folder.AddVoice(Voice);
        File.Delete(_folder.PathOf($"{Voice}{ending}"));

        Assert.That(PiperModelFiles.Find(_folder.Options, Voice), Is.Null);
    }

    /// <summary>A second file that is damaged, or doesn't say both things, makes it no voice.</summary>
    [TestCase("""{ "audio": """)]
    [TestCase("null")]
    [TestCase("""{ "audio": null, "num_speakers": 9 }""")]
    [TestCase("""{ "audio": { "quality": "medium" }, "num_speakers": 9 }""")]
    [TestCase("""{ "audio": { "sample_rate": 22050 } }""")]
    public void AVoiceWhoseFileSaysTooLittle_IsNotFound(string says)
    {
        _folder.AddVoice(Voice, says);

        Assert.That(PiperModelFiles.Find(_folder.Options, Voice), Is.Null);
    }

    /// <summary>A file another program keeps to itself, as a download still busy does, can't be read either.</summary>
    [Test]
    public void AVoiceWhoseFileIsHeld_IsNotFound()
    {
        _folder.AddVoice(Voice);
        using var held = new FileStream(_folder.PathOf($"{Voice}.onnx.json"), FileMode.Open, FileAccess.ReadWrite,
            FileShare.None);

        Assert.That(PiperModelFiles.Find(_folder.Options, Voice), Is.Null);
    }

    /// <summary>With no folder in the settings there is nowhere to look. A null arrives as one.</summary>
    [Test]
    public void WithNoFolder_NothingIsFound()
    {
        var nowhere = new PiperVoiceOptions { VoicesFolder = null! };

        Assert.That(PiperModelFiles.Find(nowhere, Voice), Is.Null);
    }
}
