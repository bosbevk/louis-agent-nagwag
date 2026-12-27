using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware.Power;
using Nagwag.Testing;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat.Hardware.Power;

/// <summary>
/// Whether the camera has its power, on an ordinary folder laid out as the kernel's is: a folder for each camera chip
/// its driver has, with one word in a file inside it. Only one chip and one of two words say anything.
/// </summary>
/// <seealso href="https://github.com/torvalds/linux/blob/master/Documentation/ABI/testing/sysfs-devices-power">the kernel's page on that file, with all its words</seealso>
public sealed class SysfsCameraPowerTests
{
    private const string Camera = "10-001a";
    private const string Active = "active\n";
    private const string Suspended = "suspended\n";

    private string _folder = null!;

    /// <summary>A driver with no camera chip yet.</summary>
    [SetUp]
    public void LayOutTheFolder() => _folder = Directory.CreateTempSubdirectory("nagwag-camera-power-").FullName;

    /// <summary>Takes the folder away.</summary>
    [TearDown]
    public void TakeTheFolderAway() => Directory.Delete(_folder, true);

    /// <summary>
    /// Two whole words say on and off. A chip on its way from one to the other, one the kernel doesn't switch, a word
    /// nobody knows and no file at all are not known, and never off.
    /// </summary>
    [TestCase(Active, CameraPowerStatus.On, TestName = "TheKernelsWord_SaysIt(active)")]
    [TestCase(Suspended, CameraPowerStatus.Off, TestName = "TheKernelsWord_SaysIt(suspended)")]
    [TestCase("asleep\n", CameraPowerStatus.NotKnown, TestName = "TheKernelsWord_SaysIt(a word nobody knows)")]
    [TestCase(null, CameraPowerStatus.NotKnown, TestName = "TheKernelsWord_SaysIt(no file)")]
    [TestCase("suspending\n", CameraPowerStatus.NotKnown, TestName = "TheKernelsWord_SaysIt(suspending)")]
    [TestCase("resuming\n", CameraPowerStatus.NotKnown, TestName = "TheKernelsWord_SaysIt(resuming)")]
    [TestCase("unsupported\n", CameraPowerStatus.NotKnown, TestName = "TheKernelsWord_SaysIt(unsupported)")]
    [TestCase("error\n", CameraPowerStatus.NotKnown, TestName = "TheKernelsWord_SaysIt(error)")]
    [TestCase("suspended", CameraPowerStatus.NotKnown, TestName = "TheKernelsWord_SaysIt(no line end)")]
    [TestCase("", CameraPowerStatus.NotKnown, TestName = "TheKernelsWord_SaysIt(empty)")]
    public async Task TheKernelsWord_SaysIt(string? text, CameraPowerStatus expected)
    {
        PutChip(_folder, Camera, text);

        Assert.That(await ReadAsync(_folder), Is.EqualTo(expected));
    }

    /// <summary>With no camera chip, or on a machine that has no such driver, nobody can tell.</summary>
    [Test]
    public async Task WithNoSuchChip_ItIsNotKnown()
    {
        PutChip(_folder, "10-000c", Suspended);
        Directory.CreateDirectory(Path.Combine(_folder, "module"));

        Assert.That(await ReadAsync(_folder), Is.EqualTo(CameraPowerStatus.NotKnown), "with another chip alone");
        Assert.That(await ReadAsync(Path.Combine(_folder, "none")), Is.EqualTo(CameraPowerStatus.NotKnown),
            "with no such driver");
    }

    /// <summary>With two of them nobody can tell, since one that is off says nothing of the other.</summary>
    [TestCase(Suspended, Active)]
    [TestCase(Suspended, Suspended)]
    public async Task WithTwoSuchChips_ItIsNotKnown(string first, string second)
    {
        PutChip(_folder, Camera, first);
        PutChip(_folder, "11-001a", second);

        Assert.That(await ReadAsync(_folder), Is.EqualTo(CameraPowerStatus.NotKnown));
    }

    /// <summary>What the kernel lists is only a link to where the chip is, and it is followed.</summary>
    [Test]
    public async Task AChipThatIsALink_IsFollowed()
    {
        string devices = Directory.CreateDirectory(Path.Combine(_folder, "devices")).FullName;
        string listed = Directory.CreateDirectory(Path.Combine(_folder, "listed")).FullName;
        PutChip(devices, Camera, Suspended);

        // The kernel's own link is a relative one. That reads the same: whoever opens a path through a link follows it
        // from the folder the link stands in, and the reader never looks at where it points.
        FolderLink.Make(Path.Combine(listed, Camera), Path.Combine(devices, Camera));

        Assert.That(await ReadAsync(listed), Is.EqualTo(CameraPowerStatus.Off));
    }

    /// <summary>A file this program may not read is not known either, and no failure.</summary>
    [Test]
    public async Task AFileThatMayNotBeRead_IsNotKnown()
    {
        PutChip(_folder, Camera, Suspended);
        var refused = new SysfsCameraPower(_folder, _ => throw new UnauthorizedAccessException());

        Assert.That(await refused.ReadStatusAsync(CancellationToken.None), Is.EqualTo(CameraPowerStatus.NotKnown));
    }

    /// <summary>A read that is given up on before it has begun asks the kernel for nothing.</summary>
    [Test]
    public void AReadGivenUpOnBefore_AsksTheKernelForNothing()
    {
        PutChip(_folder, Camera, Active);
        var asked = new List<string>();
        var power = new SysfsCameraPower(_folder, path =>
        {
            asked.Add(path);
            return File.ReadAllText(path);
        });

        var read = power.ReadStatusAsync(new CancellationToken(canceled: true));

        Assert.That((read.IsCanceled, asked.Count), Is.EqualTo((true, 0)));
    }

    /// <summary>It looks where the kernel lists the chips of the Eye's own camera, and nowhere else.</summary>
    [Test]
    public void ItsFolder_IsTheKernelsOwn() =>
        Assert.That(SysfsCameraPower.KernelFolder, Is.EqualTo("/sys/bus/i2c/drivers/imx708"));

    /// <summary>Reads the power of the camera listed in this folder.</summary>
    private static Task<CameraPowerStatus> ReadAsync(string folder) =>
        new SysfsCameraPower(folder, File.ReadAllText).ReadStatusAsync(CancellationToken.None);

    /// <summary>Puts a chip in a folder by its name, with the text of its power's file or no such file.</summary>
    private static void PutChip(string folder, string name, string? text)
    {
        string power = Directory.CreateDirectory(Path.Combine(folder, name, "power")).FullName;
        if (text is not null) File.WriteAllText(Path.Combine(power, "runtime_status"), text);
    }
}
