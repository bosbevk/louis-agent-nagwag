using System.Security.Cryptography;
using Nagwag.Spotter.RfDetr.Files;
using Nagwag.Spotter.RfDetr.Loading;

namespace Nagwag.Spotter.RfDetr.Tests.Loading;

/// <summary>
/// The runtime is loaded only when its folder holds the very files and nothing else, each by its own full path and in
/// their order. The files here are small stand-ins under the real names, and nothing is really loaded.
/// </summary>
public sealed class RuntimeLibrariesTests
{
    private string _folder = "";
    private List<PinnedFile> _pins = [];

    /// <summary>The stand-ins as the processor's runtime.</summary>
    private RuntimeFiles Files => RuntimeFiles.Processor with { Pins = _pins };

    /// <summary>Gives each test a folder with a stand-in under each of the runtime's names.</summary>
    [SetUp]
    public void MakeTheFolder()
    {
        _folder = Directory.CreateTempSubdirectory("nagwag-runtime-").FullName;
        _pins = [];
        foreach (var (name, number) in PinnedFiles.Runtime.Select((file, at) => (file.Name, (byte)at)))
        {
            byte[] bytes = [number, 1, 2, 3];
            File.WriteAllBytes(PathOf(name), bytes);
            _pins.Add(new PinnedFile(name, bytes.Length, Convert.ToHexStringLower(SHA256.HashData(bytes))));
        }
    }

    /// <summary>Takes the folder away.</summary>
    [TearDown]
    public void DeleteTheFolder() => Directory.Delete(_folder, recursive: true);

    /// <summary>One wrong byte in the file that is loaded last, and not even the first is loaded.</summary>
    [Test]
    public void OneByteChangedInTheLastFile_LoadsNothing()
    {
        File.WriteAllBytes(PathOf(_pins[^1].Name), [4, 1, 2, 0]);
        var loader = new NotingLoader();

        AssertRefused(loader, PinnedFileFault.OtherFile, _pins[^1].Name);
        Assert.That(loader.Loaded, Is.Empty);
    }

    /// <summary>The five are loaded by their full paths, the one the others lean on first.</summary>
    [Test]
    public async Task TheRightFiveFiles_AreLoadedInOrder()
    {
        var loader = new NotingLoader();

        using var libraries = await LoadAsync(loader);

        Assert.That(loader.Loaded, Is.EqualTo(new[]
        {
            PathOf("tbb12.dll"), PathOf("openvino.dll"), PathOf("openvino_c.dll"),
            PathOf("openvino_onnx_frontend.dll"), PathOf("openvino_intel_cpu_plugin.dll")
        }));
    }

    /// <summary>A file we don't know beside them refuses them all.</summary>
    [Test]
    public void AnExtraFile_IsRefused()
    {
        File.WriteAllBytes(PathOf("version.dll"), [1]);
        var loader = new NotingLoader();

        AssertRefused(loader, PinnedFileFault.ExtraFile, "version.dll");
        Assert.That(loader.Loaded, Is.Empty);
    }

    /// <summary>A folder beside them does too, since the runtime would look for its parts in one.</summary>
    [Test]
    public void AFolderBesideThem_IsRefused()
    {
        Directory.CreateDirectory(PathOf("openvino-2026.5.1"));
        var loader = new NotingLoader();

        AssertRefused(loader, PinnedFileFault.ExtraFile, "openvino-2026.5.1");
        Assert.That(loader.Loaded, Is.Empty);
    }

    /// <summary>One file that isn't there, and none is loaded.</summary>
    [Test]
    public void AMissingFile_IsMissing()
    {
        File.Delete(PathOf("openvino_c.dll"));
        var loader = new NotingLoader();

        AssertRefused(loader, PinnedFileFault.Missing, "openvino_c.dll");
        Assert.That(loader.Loaded, Is.Empty);
    }

    /// <summary>On another kind of computer no file is looked for, so a folder that isn't there says nothing.</summary>
    [Test]
    public void AnotherSystem_IsRefusedBeforeAnythingOpens()
    {
        var loader = new NotingLoader { SuitsThisSystem = false };

        Assert.That(
            async () => await RuntimeLibraries.LoadAsync(PathOf("nowhere"), Files, loader, CancellationToken.None),
            Throws.TypeOf<PinnedFileException>()
                .With.Property(nameof(PinnedFileException.Fault)).EqualTo(PinnedFileFault.OtherSystem));
        Assert.That(loader.Loaded, Is.Empty);
    }

    /// <summary>Our imports get the one library they name, and no name goes on to the system's own search.</summary>
    [Test]
    public async Task AnyOtherName_IsRefusedByTheResolver()
    {
        var loader = new NotingLoader();

        using var libraries = await LoadAsync(loader);

        Assert.That(loader.Answer, Is.Not.Null);
        Assert.That(loader.Answer!("openvino_c"), Is.EqualTo((nint)3));
        foreach (var other in new[] { "openvino", "openvino_c.dll", "kernel32", "" })
            Assert.That(() => loader.Answer!(other), Throws.TypeOf<DllNotFoundException>(), other);
    }

    /// <summary>A library the system says came from somewhere else is refused, and nothing answers for it.</summary>
    [Test]
    public void ALibraryFromAnotherPlace_IsRefused()
    {
        var loader = new NotingLoader { CameFrom = PathOf("elsewhere.dll") };

        AssertRefused(loader, PinnedFileFault.OtherFile, "tbb12.dll");
        Assert.That(loader.Answer, Is.Null);
    }

    /// <summary>A file the system can't load is one we can't open, and no failure of its own kind comes out.</summary>
    [TestCase(typeof(DllNotFoundException))]
    [TestCase(typeof(BadImageFormatException))]
    public void ALibraryTheSystemCantLoad_IsUnreadable(Type failure)
    {
        var loader = new NotingLoader { Failure = (Exception)Activator.CreateInstance(failure)! };

        AssertRefused(loader, PinnedFileFault.Unreadable, "tbb12.dll");
    }

    /// <summary>Once loaded, the files stay held, so none can be written over or put in another's place.</summary>
    [Test]
    [Platform("Win", Reason = "Only Windows refuses a write to a file another has open for reading.")]
    public async Task WhileHeld_AFileCantBeReplaced()
    {
        using var libraries = await LoadAsync(new NotingLoader());

        Assert.That(() => File.WriteAllBytes(PathOf("openvino.dll"), [9]), Throws.InstanceOf<IOException>());
        Assert.That(() => File.Delete(PathOf("tbb12.dll")), Throws.InstanceOf<IOException>());
    }

    /// <summary>Loads the stand-ins of the test's folder.</summary>
    private Task<RuntimeLibraries> LoadAsync(NotingLoader loader) =>
        RuntimeLibraries.LoadAsync(_folder, Files, loader, CancellationToken.None);

    /// <summary>Where a file of this name lies in the test's folder.</summary>
    private string PathOf(string name) => Path.Combine(_folder, name);

    /// <summary>Loading is refused with this fault, told of this file.</summary>
    private void AssertRefused(NotingLoader loader, PinnedFileFault fault, string fileName) =>
        Assert.That(
            async () => await LoadAsync(loader),
            Throws.TypeOf<PinnedFileException>()
                .With.Property(nameof(PinnedFileException.Fault)).EqualTo(fault)
                .And.Property(nameof(PinnedFileException.FileName)).EqualTo(fileName));
}
