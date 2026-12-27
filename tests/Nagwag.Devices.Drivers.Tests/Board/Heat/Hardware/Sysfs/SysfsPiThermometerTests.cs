using Nagwag.Devices.Drivers.Board.Heat.Hardware.Sysfs;
using Nagwag.Testing;

namespace Nagwag.Devices.Drivers.Tests.Board.Heat.Hardware.Sysfs;

/// <summary>
/// The Pi's own thermometer, on an ordinary folder laid out as the kernel's is: a folder for each zone, with what it
/// measures in one file and how warm that is, in thousandths of a degree, in another.
/// </summary>
/// <seealso href="https://github.com/torvalds/linux/blob/master/drivers/thermal/thermal_sysfs.c">the kernel's code, which writes a whole number and a line end, or gives an error</seealso>
public sealed class SysfsPiThermometerTests
{
    private string _folder = null!;

    /// <summary>A machine with no zone yet.</summary>
    [SetUp]
    public void LayOutTheFolder() => _folder = Directory.CreateTempSubdirectory("nagwag-heat-").FullName;

    /// <summary>Takes the folder away.</summary>
    [TearDown]
    public void TakeTheFolderAway() => Directory.Delete(_folder, true);

    /// <summary>A whole number with its line end is that many thousandths of a degree.</summary>
    [Test]
    public async Task AWholeNumber_IsInThousandths()
    {
        PutZone(_folder, 0, "cpu-thermal", "48312\n");

        Assert.That(await ReadAsync(_folder), Is.EqualTo(48.312));
    }

    /// <summary>
    /// Anything but one whole number with its line end is none, and never 0. A number without its line end may be cut
    /// off, and a part of one reads as cool.
    /// </summary>
    [TestCase(null, TestName = "ATemperatureThatIsntWhole_IsNotKnown(no file)")]
    [TestCase("", TestName = "ATemperatureThatIsntWhole_IsNotKnown(empty)")]
    [TestCase("\n", TestName = "ATemperatureThatIsntWhole_IsNotKnown(only a line end)")]
    [TestCase("hot\n", TestName = "ATemperatureThatIsntWhole_IsNotKnown(a word)")]
    [TestCase("48312\n48312\n", TestName = "ATemperatureThatIsntWhole_IsNotKnown(two lines)")]
    [TestCase("483", TestName = "ATemperatureThatIsntWhole_IsNotKnown(cut off)")]
    [TestCase("48312", TestName = "ATemperatureThatIsntWhole_IsNotKnown(no line end)")]
    public async Task ATemperatureThatIsntWhole_IsNotKnown(string? text)
    {
        PutZone(_folder, 0, "cpu-thermal", text);

        Assert.That(await ReadAsync(_folder), Is.Null);
    }

    /// <summary>The chip's zone is found by its name, wherever it stands, and no other is taken for it.</summary>
    [Test]
    public async Task TheChip_IsFoundByItsName()
    {
        PutZone(_folder, 0, "gpu-thermal", "99000\n");
        Assert.That(await ReadAsync(_folder), Is.Null, "with another zone alone");

        PutZone(_folder, 1, "cpu-thermal", "48312\n");
        Assert.That(await ReadAsync(_folder), Is.EqualTo(48.312), "with the chip's as the second");
    }

    /// <summary>What the kernel lists is only a link to where the zone is, and it is followed.</summary>
    [Test]
    public async Task AZoneThatIsALink_IsFollowed()
    {
        string devices = Directory.CreateDirectory(Path.Combine(_folder, "devices")).FullName;
        string listed = Directory.CreateDirectory(Path.Combine(_folder, "listed")).FullName;
        PutZone(devices, 0, "cpu-thermal", "48312\n");
        FolderLink.Make(Path.Combine(listed, "thermal_zone0"), Path.Combine(devices, "thermal_zone0"));

        Assert.That(await ReadAsync(listed), Is.EqualTo(48.312));
    }

    /// <summary>A machine that keeps no such folder, as a PC with Windows doesn't, has no temperature.</summary>
    [Test]
    public async Task AMachineWithoutTheFolder_HasNoTemperature() =>
        Assert.That(await ReadAsync(Path.Combine(_folder, "none")), Is.Null);

    /// <summary>A file this program may not read is no temperature either, and no failure.</summary>
    [Test]
    public async Task AFileThatMayNotBeRead_IsNotKnown()
    {
        PutZone(_folder, 0, "cpu-thermal", "48312\n");
        var refused = new SysfsPiThermometer(_folder, path =>
            Path.GetFileName(path) is "temp" ? throw new UnauthorizedAccessException() : File.ReadAllText(path));

        Assert.That(await refused.ReadCelsiusAsync(CancellationToken.None), Is.Null);
    }

    /// <summary>A read that is given up on before it has begun asks the kernel for nothing.</summary>
    [Test]
    public void AReadGivenUpOnBefore_AsksTheKernelForNothing()
    {
        PutZone(_folder, 0, "cpu-thermal", "48312\n");
        var asked = new List<string>();
        var thermometer = new SysfsPiThermometer(_folder, path =>
        {
            asked.Add(path);
            return File.ReadAllText(path);
        });

        var read = thermometer.ReadCelsiusAsync(new CancellationToken(canceled: true));

        Assert.That((read.IsCanceled, asked.Count), Is.EqualTo((true, 0)));
    }

    /// <summary>The real thermometer looks where the kernel lists its zones.</summary>
    [Test]
    public void ItsFolder_IsTheKernelsOwn() =>
        Assert.That(SysfsPiThermometer.KernelFolder, Is.EqualTo("/sys/class/thermal"));

    /// <summary>Reads the thermometer listed in this folder.</summary>
    private static Task<double?> ReadAsync(string folder) =>
        new SysfsPiThermometer(folder, File.ReadAllText).ReadCelsiusAsync(CancellationToken.None);

    /// <summary>Puts a zone in a folder: what it measures, and its temperature's text or no such file.</summary>
    private static void PutZone(string folder, int number, string type, string? temperature)
    {
        string zone = Directory.CreateDirectory(Path.Combine(folder, $"thermal_zone{number}")).FullName;
        File.WriteAllText(Path.Combine(zone, "type"), $"{type}\n");
        if (temperature is not null) File.WriteAllText(Path.Combine(zone, "temp"), temperature);
    }
}
