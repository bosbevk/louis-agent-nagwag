using System.IO.Compression;
using System.Text;

namespace Nagwag.Rules.Tests.Hardware.Privacy;

/// <summary>
/// Keeps a private number or a secret out of every bench run. Each kind is planted alone, beside the lines that look
/// like it and must pass. The addresses are the ones RFC 9542 keeps for documentation.
/// </summary>
public sealed class RunPrivacyTests
{
    private const string Run = "hardware/eye/bench/2026-12-28-x/";
    private const string Log = "logs/service.log";
    private const string Address = "00:00:5E:00:53:01";
    private const string NotReal = "not-a-real-one";
    private const string Begin = "-----BEGIN ";

    private static readonly (string Line, string Kind)[] Planted =
    [
        (Address, "an address"),
        ("00-00-5E-00-53-00", "an address"),
        ($"macaddr={Address}", "an address"),
        ($"MAC:{Address}", "an address"),
        ($"at {Address}.", "an address"),
        ("inet6 fe80::200:5eff:fe00:5301/64", "an address"),
        ("Serial\t\t: 10000000deadbeef", "a board's serial number"),
        ("serial=deadbeef", "a board's serial number"),
        ("00000000deadbeef", "a board's serial number"),
        ($"{Begin}PRIVATE KEY-----", "a private key"),
        ($"{Begin}OPENSSH PRIVATE KEY-----", "a private key"),
        ($"Token={NotReal}", "a secret's setting"),
        ($$"""{ "apiToken": "{{NotReal}}" }""", "a secret's setting"),
        ($"wifi_psk = {NotReal}", "a secret's setting"),
        ($"Authorization: Bearer {NotReal}", "a secret's setting"),
        ($"api_key={NotReal}", "a secret's setting"),
        ($$"""{ "x-api-key": "{{NotReal}}" }""", "a secret's setting"),
        ("""{ "serial": "deadbeef" }""", "a board's serial number"),
        ("usb 1-1: SerialNumber: deadbeef", "a board's serial number"),
        ("Serial number: deadbeef", "a board's serial number"),
        ("""{ "serialNumber": "deadbeef" }""", "a board's serial number"),
        ("HLK-LD2410_0000", "a radar's name"),
        ("HLK-LD2410C-0A1B", "a radar's name"),
        ("psk=\"not a real pass phrase\"", "a secret's setting"),
        ("psk='not a real pass phrase'", "a secret's setting"),
        ("psk=\"a b c d e", "a secret's setting"),
        ($"PublicKeyToken=b77a5c561934e089 Token={NotReal}", "a secret's setting"),
        ("RefreshPublicKeyToken=b77a5c561934e089", "a secret's setting")
    ];

    private string _base = "";

    /// <summary>Chooses the folder a test may plant its tree in.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>Every run filed under hardware/ holds nothing private.</summary>
    [Test]
    public void EveryRunInTheRepository_HoldsNothingPrivate() =>
        Assert.That(RunPrivacyRules.Find(RepositoryFiles.FindRoot()), Is.Empty);

    /// <summary>The repository's runs are read, so the rule is not passing over an empty tree.</summary>
    [Test]
    public void TheRepositorysRuns_AreRead() =>
        Assert.That(
            RunPrivacyRules.FilesRead(RepositoryFiles.FindRoot()).Select(Path.GetFileName),
            Does.Contain("README.md"));

    /// <summary>Each kind, planted alone, is named by its file and line.</summary>
    [TestCaseSource(nameof(Planted))]
    public void APlantedLine_IsNamedByFileAndLine((string Line, string Kind) planted)
    {
        Plant(Log, $"a quiet line\n{planted.Line}\n");

        Assert.That(RunPrivacyRules.Find(_base), Is.EqualTo(new[] { $"{Run}{Log}:2: {planted.Kind}" }));
    }

    /// <summary>A finding never repeats what it found, since a test's output is public too.</summary>
    [TestCaseSource(nameof(Planted))]
    public void AFinding_NeverHoldsThePlantedText((string Line, string Kind) planted)
    {
        Plant(Log, planted.Line);

        Assert.That(RunPrivacyRules.Find(_base), Has.None.Contains(planted.Line));
    }

    /// <summary>A line that only looks like one of the kinds passes.</summary>
    [TestCase("2026-12-28T10:30:05Z")]
    [TestCase("2026-12-28-10-30-05")]
    [TestCase("AA FF 03 00 55 CC 1B 2C")]
    [TestCase("00:00:5E:00:53:01:02:03:04")]
    [TestCase("00:00:00:00:00:00")]
    [TestCase("FF:FF:FF:FF:FF:FF")]
    [TestCase("reserved 0x000000001bffffff")]
    [TestCase("usb usb1: SerialNumber: 3f980000.usb")]
    [TestCase("serial: 3f980000.usb")]
    [TestCase("console /dev/serial0")]
    [TestCase("commit 420d4395aa0b1c2d3e4f5a6b7c8d9e0f1a2b3c4d")]
    [TestCase("sha256 10000000deadbeef10000000deadbeef10000000deadbeef10000000deadbeef")]
    [TestCase("0000000000001000 00000000ffffff00")]
    [TestCase("password=[removed]")]
    [TestCase("""{ "token": "[removed]" }""")]
    [TestCase("InputTokens=12345678")]
    [TestCase("a short-lived token: it carries who calls")]
    [TestCase("-----BEGIN PUBLIC KEY-----")]
    [TestCase("HLK-LD2410C")]
    [TestCase("api_key=[removed]")]
    [TestCase("an api-key: it grants nothing")]
    [TestCase("""{ "serial": "[removed]" }""")]
    [TestCase("""{ "serial": "3f980000.usb" }""")]
    [TestCase("Mfr=3, Product=2, SerialNumber=1")]
    [TestCase("SerialNumber: [removed]")]
    [TestCase("psk=\"[removed]\"")]
    [TestCase("System.Runtime, Version=10.0.0.0, PublicKeyToken=b77a5c561934e089")]
    public void ALineThatOnlyLooksLikeOne_Passes(string line)
    {
        Plant(Log, line);

        Assert.That(RunPrivacyRules.Find(_base), Is.Empty);
    }

    /// <summary>A run's README and its bench's index are read like any log.</summary>
    [TestCase("hardware/eye/bench/2026-12-28-x/README.md")]
    [TestCase("hardware/eye/bench/README.md")]
    public void AnAddressInAReadme_IsNamed(string path)
    {
        Plant($"../../../../{path}", $"# Run\n\n{Address}\n");

        Assert.That(RunPrivacyRules.Find(_base), Is.EqualTo(new[] { $"{path}:3: an address" }));
    }

    /// <summary>A gzipped log is opened.</summary>
    [Test]
    public void AnAddressInAGzip_IsNamed()
    {
        PlantGzip("logs/soak.log.gz", $"one\ntwo\n{Address}\n");

        Assert.That(RunPrivacyRules.Find(_base), Is.EqualTo(new[] { $"{Run}logs/soak.log.gz:3: an address" }));
    }

    /// <summary>A file PowerShell wrote in UTF-16 is read.</summary>
    [Test]
    public void AnAddressInUtf16_IsNamed()
    {
        File.WriteAllText(PlacedAt("logs/show.txt"), Address, Encoding.Unicode);

        Assert.That(RunPrivacyRules.Find(_base), Is.EqualTo(new[] { $"{Run}logs/show.txt:1: an address" }));
    }

    /// <summary>A .gz that won't open is named, never passed over.</summary>
    [Test]
    public void AGzipThatWontOpen_IsNamed()
    {
        Plant("logs/broken.log.gz", "this is no gzip");

        Assert.That(
            RunPrivacyRules.Find(_base),
            Is.EqualTo(new[] { $"{Run}logs/broken.log.gz: a .gz that won't open" }));
    }

    /// <summary>A .gz cut off halfway is named, not read as if it were whole.</summary>
    [Test]
    public void AGzipCutOffHalfway_IsNamed()
    {
        string lines = string.Join('\n', Enumerable.Range(0, 2000).Select(n => $"line {n} of {n * 7919 % 10007}"));
        PlantGzip("logs/cut.log.gz", $"{Address}\n{lines}\n");
        byte[] whole = File.ReadAllBytes(PlacedAt("logs/cut.log.gz"));
        File.WriteAllBytes(PlacedAt("logs/cut.log.gz"), whole[..(whole.Length / 2)]);

        Assert.That(
            RunPrivacyRules.Find(_base),
            Is.EqualTo(new[] { $"{Run}logs/cut.log.gz: a .gz that won't open" }));
    }

    /// <summary>
    /// A name that holds a private number is one finding, which stops at the last clean part and so never prints the
    /// name. Its lines are not read, since each finding there would print the path.
    /// </summary>
    [TestCase("photos/HLK-LD2410_0000.jpg", "photos", "a radar's name", "HLK-LD2410_0000")]
    [TestCase("logs/00-00-5E-00-53-01.log", "logs", "an address", "00-00-5E-00-53-01")]
    [TestCase("logs/00-00-5E-00-53-01/show.txt", "logs", "an address", "00-00-5E-00-53-01")]
    [TestCase("logs/10000000deadbeef.log", "logs", "a board's serial number", "10000000deadbeef")]
    public void ANameThatHoldsOne_IsNamedWithoutBeingPrinted(string path, string clean, string kind, string name)
    {
        Plant(path, Address);

        List<string> findings = RunPrivacyRules.Find(_base);

        Assert.That(findings, Has.None.Contains(name));
        Assert.That(findings, Is.EqualTo(new[] { $"{Run}{clean}: a name in it holds {kind}" }));
    }

    /// <summary>A radar's model and a picture's time in a name are not private.</summary>
    [TestCase("photos/HLK-LD2410C.jpg")]
    [TestCase("photos/2026-12-20_21-00-05_BOTH.jpg")]
    public void ANameThatOnlyLooksLikeOne_Passes(string path)
    {
        Plant(path, "x");

        Assert.That(RunPrivacyRules.Find(_base), Is.Empty);
    }

    /// <summary>A file named for a secret is named, whatever it holds.</summary>
    [TestCase("logs/token.txt")]
    [TestCase("logs/settings.json")]
    [TestCase("logs/AppSettings.json")]
    [TestCase("credentials.log.gz")]
    public void AFileNamedForASecret_IsNamed(string path)
    {
        if (path.EndsWith(".gz", StringComparison.Ordinal)) PlantGzip(path, "x");
        else Plant(path, "x");

        Assert.That(RunPrivacyRules.Find(_base), Is.EqualTo(new[] { $"{Run}{path}: a file's name" }));
    }

    /// <summary>A picture's bytes are chance, so it is not read.</summary>
    [TestCase("photos/a.jpg")]
    [TestCase("photos/a.PNG")]
    public void APicture_IsNotRead(string path)
    {
        Plant(path, Address);

        Assert.That(RunPrivacyRules.Find(_base), Is.Empty);
    }

    /// <summary>Writes a file inside the planted run.</summary>
    private void Plant(string path, string text) => File.WriteAllText(PlacedAt(path), text);

    /// <summary>Writes a gzipped file inside the planted run.</summary>
    private void PlantGzip(string path, string text)
    {
        using var gzip = new GZipStream(File.Create(PlacedAt(path)), CompressionMode.Compress);
        gzip.Write(Encoding.UTF8.GetBytes(text));
    }

    /// <summary>Where a file of the planted run goes, its folder made.</summary>
    private string PlacedAt(string path)
    {
        string file = Path.GetFullPath(Path.Combine(_base, Run, path));
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        return file;
    }
}
