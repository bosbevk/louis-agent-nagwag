using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Drivers.Motors.Hardware.Pwm;

namespace Nagwag.Devices.Drivers.Tests.Motors.Hardware.Pwm;

/// <summary>
/// The kernel's switch for a pulse, on an ordinary folder laid out as the kernel's is. The test plays the kernel in
/// each pause: it takes what was exported, and puts a channel's files there when it is ready.
/// </summary>
/// <seealso href="https://docs.kernel.org/driver-api/pwm.html">the kernel's page on pulses, with its sysfs files</seealso>
public sealed class SysfsPwmEnableTests
{
    /// <summary>The channel's three files, by the kernel's names.</summary>
    private const string Enable = "enable", Period = "period", DutyCycle = "duty_cycle";

    /// <summary>The channel, by its number, which is what an export writes.</summary>
    private const int Channel = 1;

    /// <summary>Far more pauses than fit in the bound, so a wait with no bound fails here and doesn't hang.</summary>
    private const int MostPauses = 10_000;

    private readonly List<string> _exports = [];
    private readonly Dictionary<int, Action> _kernelActs = [];
    private string _chip = null!;
    private FakeTimeProvider _clock = null!;
    private int _pauses;
    private SysfsPwmEnable _enable = null!;

    /// <summary>A chip with no channel exported yet.</summary>
    [SetUp]
    public void LayOutTheChip()
    {
        _chip = Directory.CreateTempSubdirectory("nagwag-pulse-").FullName;
        File.WriteAllText(ExportFile, "");
        _exports.Clear();
        _kernelActs.Clear();
        _pauses = 0;
        _clock = new FakeTimeProvider();
        _enable = new SysfsPwmEnable(_chip, Channel, _clock, Pause);
    }

    /// <summary>Takes the chip's folder away, a file this test locked too.</summary>
    [TearDown]
    public void TakeTheChipAway()
    {
        foreach (string file in Directory.GetFiles(_chip, "*", SearchOption.AllDirectories))
            File.SetAttributes(file, FileAttributes.Normal);
        Directory.Delete(_chip, true);
    }

    private string ExportFile => Path.Combine(_chip, "export");

    /// <summary>
    /// A channel that isn't there is exported once and waited for, until the last of its files has come, whichever that
    /// one is.
    /// </summary>
    [TestCase(Enable)]
    [TestCase(Period)]
    [TestCase(DutyCycle)]
    public void AMissingChannel_IsExportedOnce_AndWaitedForUntilItsFilesAreThere(string last)
    {
        _kernelActs[1] = () => PutAllFilesBut(last);
        _kernelActs[2] = () => Put(last, "0\n");

        bool isOn = _enable.IsOn();

        Assert.That(isOn, Is.False);
        Assert.That(ExportsSoFar(), Is.EqualTo(new[] { "1" }));
        Assert.That(_pauses, Is.EqualTo(2));
    }

    /// <summary>
    /// A file that is there but not ours to write yet is waited for too: the board's rule grants it a moment after the
    /// export.
    /// </summary>
    [TestCase(Enable)]
    [TestCase(Period)]
    [TestCase(DutyCycle)]
    public void AFileNotGrantedYet_IsWaitedFor(string last)
    {
        PutAllFiles();
        File.SetAttributes(PathOf(last), FileAttributes.ReadOnly);
        if (CanBeWritten(PathOf(last))) Assert.Ignore("This user may write a read-only file, as root may.");
        _kernelActs[2] = () => File.SetAttributes(PathOf(last), FileAttributes.Normal);

        bool isOn = _enable.IsOn();

        Assert.That(isOn, Is.False);
        Assert.That(ExportsSoFar(), Is.Empty);
        Assert.That(_pauses, Is.EqualTo(2));
    }

    /// <summary>
    /// A channel whose files don't come in a second fails, and one whose files came late is found by the next try,
    /// which exports nothing.
    /// </summary>
    [Test]
    public void AChannelWhoseFilesNeverCome_FailsAtItsBound()
    {
        var asked = _clock.GetUtcNow();
        _kernelActs[1] = () => PutAllFilesBut(DutyCycle);

        Assert.That(() => _enable.IsOn(), Throws.TypeOf<TimeoutException>());
        Assert.That(_clock.GetUtcNow() - asked, Is.EqualTo(TimeSpan.FromSeconds(1)));

        Put(DutyCycle, "0\n");
        Assert.That(() => _enable.IsOn(), Is.False);
        Assert.That(ExportsSoFar(), Is.EqualTo(new[] { "1" }));
    }

    /// <summary>
    /// A channel a dead program left there and on is read as on, turned off and read as off, with nothing exported and
    /// no wait.
    /// </summary>
    [Test]
    public void AChannelAlreadyThereAndOn_IsNotExportedAgain()
    {
        PutAllFiles();
        Put(Enable, "1\n");

        bool before = _enable.IsOn();
        _enable.TurnOff();
        bool after = _enable.IsOn();

        Assert.That((before, after), Is.EqualTo((true, false)));
        Assert.That(File.ReadAllText(PathOf(Enable)).Trim(), Is.EqualTo("0"));
        Assert.That(ExportsSoFar(), Is.Empty);
        Assert.That(_pauses, Is.Zero);
    }

    /// <summary>The kernel's 1 is on and its 0 is off, each with its line end.</summary>
    [TestCase("1\n", true)]
    [TestCase("0\n", false)]
    public void TheEnableFile_IsReadAndWritten(string text, bool isOn)
    {
        PutAllFiles();
        Put(Enable, text);

        Assert.That(_enable.IsOn(), Is.EqualTo(isOn));

        _enable.TurnOff();
        Assert.That(File.ReadAllText(PathOf(Enable)).Trim(), Is.EqualTo("0"));
    }

    /// <summary>Anything the kernel doesn't write there is neither on nor off.</summary>
    [TestCase("")]
    [TestCase("2\n")]
    [TestCase("10\n")]
    [TestCase("off\n")]
    public void AnEnableFileThatSaysNeither_Fails(string text)
    {
        PutAllFiles();
        Put(Enable, text);

        Assert.That(() => _enable.IsOn(), Throws.TypeOf<IOException>());
    }

    /// <summary>
    /// A chip the board doesn't have fails at once, with no wait, and turning off a channel that isn't there fails and
    /// makes no file of its own.
    /// </summary>
    [Test]
    public void AChipOrAChannelThatIsntThere_FailsAtOnce_AndMakesNothing()
    {
        string noChip = Path.Combine(_chip, "pwmchip9");
        var onNoChip = new SysfsPwmEnable(noChip, Channel, _clock, Pause);

        Assert.That(() => onNoChip.IsOn(), Throws.TypeOf<DirectoryNotFoundException>());
        Assert.That(() => _enable.TurnOff(), Throws.TypeOf<DirectoryNotFoundException>());

        Assert.That(_pauses, Is.Zero);
        Assert.That(Directory.GetFileSystemEntries(_chip), Is.EqualTo(new[] { ExportFile }));
    }

    /// <summary>A pause between two looks: time passes, and the kernel does what the test set for this one.</summary>
    private void Pause(TimeSpan length)
    {
        _pauses++;
        Assert.That(_pauses, Is.LessThan(MostPauses), "The wait has no bound.");

        TakeTheExport();
        if (_kernelActs.TryGetValue(_pauses, out var act)) act();
        _clock.Advance(length);
    }

    /// <summary>Every channel exported so far, in order.</summary>
    private List<string> ExportsSoFar()
    {
        TakeTheExport();
        return _exports;
    }

    /// <summary>Takes what was written to the export file and empties it, so a second export shows.</summary>
    private void TakeTheExport()
    {
        string written = File.ReadAllText(ExportFile);
        if (written.Length == 0) return;

        _exports.Add(written.Trim());
        File.WriteAllText(ExportFile, "");
    }

    /// <summary>Puts all the channel's files there, each as the kernel first shows it.</summary>
    private void PutAllFiles() => PutAllFilesBut("");

    /// <summary>Puts the channel's files there, all but this one.</summary>
    private void PutAllFilesBut(string missing)
    {
        foreach (string name in new[] { Enable, Period, DutyCycle })
            if (name != missing)
                Put(name, "0\n");
    }

    /// <summary>Puts one of the channel's files there with this in it, and the channel's folder first.</summary>
    private void Put(string name, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathOf(name))!);
        File.WriteAllText(PathOf(name), text);
    }

    /// <summary>One of the channel's files, by the kernel's layout.</summary>
    private string PathOf(string name) => Path.Combine(_chip, "pwm1", name);

    /// <summary>Whether this user may write the file as it stands.</summary>
    private static bool CanBeWritten(string path)
    {
        try
        {
            using var file = File.OpenWrite(path);
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
}
