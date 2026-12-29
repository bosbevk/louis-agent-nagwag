using System.Security.Cryptography;
using Nagwag.Spotter.RfDetr.Files;

namespace Nagwag.Spotter.RfDetr.Tests.Files;

/// <summary>A file is taken only when it is the very one the code names, byte for byte.</summary>
public class PinnedFileReaderTests
{
    /// <summary>The bytes of the file the tests pin.</summary>
    private static readonly byte[] Right = [1, 2, 3, 4, 5, 6, 7, 8];

    /// <summary>The pin of those bytes, under a name of the tests' own.</summary>
    private static readonly PinnedFile Pin =
        new("model.bin", Right.Length, Convert.ToHexStringLower(SHA256.HashData(Right)));

    private string _folder = "";

    /// <summary>Gives each test an empty folder.</summary>
    [SetUp]
    public void MakeTheFolder() => _folder = Directory.CreateTempSubdirectory("nagwag-spotter-").FullName;

    /// <summary>Takes the folder away.</summary>
    [TearDown]
    public void DeleteTheFolder() => Directory.Delete(_folder, recursive: true);

    /// <summary>One byte changed, the length the same, and it is another file.</summary>
    [Test]
    public void AFileWithOneByteChanged_IsAnotherFile()
    {
        Plant([1, 2, 3, 4, 5, 6, 7, 9]);

        AssertRefused(_folder, PinnedFileFault.OtherFile);
    }

    /// <summary>The file that matches comes back whole.</summary>
    [Test]
    public async Task TheRightFile_ComesBackByteForByte()
    {
        Plant(Right);

        var bytes = await PinnedFileReader.ReadAsync(_folder, Pin, CancellationToken.None);

        Assert.That(bytes, Is.EqualTo(Right));
    }

    /// <summary>No file is no file, whether only it or its whole folder is gone.</summary>
    [TestCase("")]
    [TestCase("not-there")]
    public void AMissingFile_IsMissing(string folderInside) =>
        AssertRefused(Path.Combine(_folder, folderInside), PinnedFileFault.Missing);

    /// <summary>A longer file is another one, though it begins with the very bytes that are known.</summary>
    [Test]
    public void ALongerFile_IsAnotherFile()
    {
        Plant([.. Right, 9]);

        AssertRefused(_folder, PinnedFileFault.OtherFile);
    }

    /// <summary>A folder where the file should be is refused; systems name that differently.</summary>
    [Test]
    public void AFolderInItsPlace_IsUnreadableOrMissing_NeverRead()
    {
        Directory.CreateDirectory(Path.Combine(_folder, Pin.Name));

        Assert.That(
            async () => await PinnedFileReader.ReadAsync(_folder, Pin, CancellationToken.None),
            Throws.TypeOf<PinnedFileException>());
    }

    /// <summary>A folder told from where the program happens to stand is refused.</summary>
    [TestCase("")]
    [TestCase("spotter")]
    public void AFolderThatIsNoFullPath_IsRefused(string folder) =>
        Assert.That(
            async () => await PinnedFileReader.ReadAsync(folder, Pin, CancellationToken.None),
            Throws.ArgumentException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("folder"));

    /// <summary>What goes wrong is told by the file's name, and the folder is in no word of it.</summary>
    [TestCase(false, PinnedFileFault.Missing)]
    [TestCase(true, PinnedFileFault.OtherFile)]
    public void TheMessage_NeverHoldsThePath(bool isThere, PinnedFileFault fault)
    {
        if (isThere) Plant([9]);

        var refused = Assert.ThrowsAsync<PinnedFileException>(
            () => PinnedFileReader.ReadAsync(_folder, Pin, CancellationToken.None))!;

        Assert.Multiple(() =>
        {
            Assert.That(refused.Fault, Is.EqualTo(fault));
            Assert.That(refused.FileName, Is.EqualTo(Pin.Name));
            Assert.That(refused.ToString(), Does.Not.Contain(Path.GetFileName(_folder)));
        });
    }

    /// <summary>The model's file is this one and no other.</summary>
    [Test]
    public void TheModelsPin_IsTheOneLouisSaidYesTo() =>
        Assert.That(PinnedFiles.Model, Is.EqualTo(new PinnedFile(
            "rfdetr-nano.onnx",
            116_622_229,
            "e11ec99d3ce9d63df48bdf000a1aa8b1032f5684843f76449683578f9c1893be")));

    /// <summary>Writes these bytes where the pinned file is looked for.</summary>
    private void Plant(byte[] bytes) => File.WriteAllBytes(Path.Combine(_folder, Pin.Name), bytes);

    /// <summary>Reading from this folder is refused with this fault.</summary>
    private static void AssertRefused(string folder, PinnedFileFault fault) =>
        Assert.That(
            async () => await PinnedFileReader.ReadAsync(folder, Pin, CancellationToken.None),
            Throws.TypeOf<PinnedFileException>()
                .With.Property(nameof(PinnedFileException.Fault)).EqualTo(fault));
}
