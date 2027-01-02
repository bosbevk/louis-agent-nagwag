using System.Security.Cryptography;
using Nagwag.Spotter.RfDetr.Files;
using Nagwag.Testing;

namespace Nagwag.Spotter.RfDetr.Tests.Files;

/// <summary>
/// Files a library is loaded from are taken only as a whole, the very ones and no other beside them, and stay held.
/// </summary>
public class HeldFilesTests
{
    private static readonly byte[] First = [1, 2, 3, 4];
    private static readonly byte[] Second = [5, 6, 7, 8, 9];

    /// <summary>The pins of the tests' two files.</summary>
    private static readonly PinnedFile[] Pins = [PinOf("first.bin", First), PinOf("second.bin", Second)];

    private string _folder = "";

    /// <summary>Gives each test a folder with the two files in it.</summary>
    [SetUp]
    public void MakeTheFolder()
    {
        _folder = Directory.CreateTempSubdirectory("nagwag-held-").FullName;
        File.WriteAllBytes(PathOf("first.bin"), First);
        File.WriteAllBytes(PathOf("second.bin"), Second);
    }

    /// <summary>Takes the folder away.</summary>
    [TearDown]
    public void DeleteTheFolder() => Directory.Delete(_folder, recursive: true);

    /// <summary>The right files are held, each by its full path, in the order asked.</summary>
    [Test]
    public async Task TheRightFiles_AreHeld_ByTheirFullPaths()
    {
        using var held = await HeldFiles.HoldAsync(_folder, Pins, CancellationToken.None);

        Assert.That(held.Paths, Is.EqualTo(new[] { PathOf("first.bin"), PathOf("second.bin") }));
    }

    /// <summary>While they are held nobody can write or delete one, and letting go frees them.</summary>
    [Test]
    [Platform("Win", Reason = "Only Windows refuses a write to a file another has open for reading.")]
    public async Task AHeldFile_CannotBeChanged_UntilItIsLetGo()
    {
        var held = await HeldFiles.HoldAsync(_folder, Pins, CancellationToken.None);

        Assert.That(() => File.WriteAllBytes(PathOf("first.bin"), Second), Throws.InstanceOf<IOException>());
        Assert.That(() => File.Delete(PathOf("second.bin")), Throws.InstanceOf<IOException>());

        held.Dispose();
        Assert.That(() => File.WriteAllBytes(PathOf("first.bin"), Second), Throws.Nothing);
    }

    /// <summary>One file that is another refuses them all, and none stays held.</summary>
    [Test]
    public void OneOtherFile_RefusesThemAll_AndHoldsNone()
    {
        File.WriteAllBytes(PathOf("second.bin"), [5, 6, 7, 8, 0]);

        AssertRefused(_folder, PinnedFileFault.OtherFile, "second.bin");

        Assert.That(() => File.WriteAllBytes(PathOf("first.bin"), Second), Throws.Nothing);
    }

    /// <summary>A file of the list that isn't there refuses them all.</summary>
    [Test]
    public void AMissingOne_IsMissing()
    {
        File.Delete(PathOf("second.bin"));

        AssertRefused(_folder, PinnedFileFault.Missing, "second.bin");
    }

    /// <summary>Nothing else may lie beside them, since a planted neighbour could be loaded along.</summary>
    [TestCase(false)]
    [TestCase(true)]
    public void SomethingBesideThem_IsRefused(bool isAFolder)
    {
        if (isAFolder) Directory.CreateDirectory(PathOf("extra.dll"));
        else File.WriteAllBytes(PathOf("extra.dll"), First);

        AssertRefused(_folder, PinnedFileFault.ExtraFile, "extra.dll");
    }

    /// <summary>
    /// A folder that is a link, or lies under one, is refused though its files are right: the link could be led
    /// elsewhere between the check and the loading.
    /// </summary>
    [TestCase("")]
    [TestCase("inside")]
    public async Task AFolderThatIsALink_OrLiesUnderOne_IsRefused(string below)
    {
        var target = Directory.CreateTempSubdirectory("nagwag-target-").FullName;
        var link = Path.Combine(_folder, "link");
        try
        {
            var real = Directory.CreateDirectory(Path.Combine(target, below)).FullName;
            foreach (var name in new[] { "first.bin", "second.bin" })
                File.Copy(PathOf(name), Path.Combine(real, name));
            FolderLink.Make(link, target);
            using (await HeldFiles.HoldAsync(real, Pins, CancellationToken.None))
            {
            }

            AssertRefused(Path.Combine(link, below), PinnedFileFault.Linked, null);
        }
        finally
        {
            Directory.Delete(link);
            Directory.Delete(target, recursive: true);
        }
    }

    /// <summary>A folder told from where the program happens to stand is refused.</summary>
    [Test]
    public void AFolderThatIsNoFullPath_IsRefused() =>
        Assert.That(
            async () => await HeldFiles.HoldAsync("runtime", Pins, CancellationToken.None),
            Throws.ArgumentException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("folder"));

    /// <summary>The runtime is these five files of Intel's wheel and no other, in the order they are loaded.</summary>
    [Test]
    public void ThePins_AreTheWheelsFiveFiles()
    {
        PinnedFile[] expected =
        [
            new("tbb12.dll", 337_160, "daf69a8b64d378cc75a60ee55dbcbaa48eadb4cd6d6b470030218222fe7d1179"),
            new("openvino.dll", 17_079_560, "4f16002a72f790cc7be6044b4768947c21b48e58caaf1b311c6917e2ebbfe51e"),
            new("openvino_c.dll", 234_256, "9cae5dfeaa3e62cf18b724a7761ce34ee8b11c0f2f67f6bfdba01806686cda71"),
            new("openvino_onnx_frontend.dll", 5_503_760,
                "7cd8fdb02fdb38fc2a91b559b56805cd5ac443f03ce7f173213eb675eb7391de"),
            new("openvino_intel_cpu_plugin.dll", 48_327_432,
                "e7d705ccdbb48d2acabeb3f264eb0efb70dd73aac63a05dd14fd66c00fcd1e01")
        ];

        Assert.That(PinnedFiles.Runtime, Is.EqualTo(expected));
    }

    /// <summary>The card's are these three of Microsoft's two packages, in the order they are loaded.</summary>
    [Test]
    public void TheCardsPins_AreMicrosoftsThreeFiles()
    {
        PinnedFile[] expected =
        [
            new("DirectML.dll", 18_527_776, "9c9e6d822561c6c41b90e6994b3e8857cf1d66dbfb1e0c4c799c7c89b4e92da1"),
            new("onnxruntime_providers_shared.dll", 22_040,
                "265c8daf29637cb259cac8be9f08f2cd45f3883f0f0e4949cbfddd5b4cbec3b6"),
            new("onnxruntime.dll", 17_328_152, "e7eedec6a6f26dc39dc948276a75ef6d2bee3fff944d874ceed0bbd3b97bff40")
        ];

        Assert.That(PinnedFiles.Card, Is.EqualTo(expected));
    }

    /// <summary>The pin of these bytes under this name.</summary>
    private static PinnedFile PinOf(string name, byte[] bytes) =>
        new(name, bytes.Length, Convert.ToHexStringLower(SHA256.HashData(bytes)));

    /// <summary>Where a file of this name lies in the test's folder.</summary>
    private string PathOf(string name) => Path.Combine(_folder, name);

    /// <summary>Holding this folder is refused with this fault, told of this file.</summary>
    private static void AssertRefused(string folder, PinnedFileFault fault, string? fileName) =>
        Assert.That(
            async () => await HeldFiles.HoldAsync(folder, Pins, CancellationToken.None),
            Throws.TypeOf<PinnedFileException>()
                .With.Property(nameof(PinnedFileException.Fault)).EqualTo(fault)
                .And.Property(nameof(PinnedFileException.FileName)).EqualTo(fileName));
}
