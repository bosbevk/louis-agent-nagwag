using Nagwag.Devices.Drivers.Motors.Hardware.OneWire;
using Nagwag.Devices.Drivers.Motors.Hardware.Temperature;

namespace Nagwag.Devices.Drivers.Tests.Motors.Hardware.OneWire;

/// <summary>
/// The probe's reader, on an ordinary folder laid out as the kernel's is. Every sample is assumed, its layout from the
/// kernel's source and its check byte worked out, but for one copy's nine bytes, and we have read no real probe yet.
/// </summary>
/// <seealso href="https://github.com/raspberrypi/linux/blob/rpi-6.12.y/drivers/w1/slaves/w1_therm.c">the kernel's driver, which writes the file</seealso>
public sealed class OneWireTemperatureProbeTests
{
    /// <summary>Two ids of the right shape, which belong to no real probe.</summary>
    private const string Id = "28-0123456789ab", OtherId = "28-00000000cdef";

    /// <summary>One good reading at 12 bits, 23.125 °C: its nine bytes, and both of its lines.</summary>
    private const string Good = "72 01 4b 46 7f ff 0e 10 57",
        GoodFirstLine = $"{Good} : crc=57 YES\n",
        GoodSecondLine = $"{Good} t=23125\n";

    private string _folder = null!;

    /// <summary>A folder with no probe in it yet.</summary>
    [SetUp]
    public void LayOutTheFolder() => _folder = Directory.CreateTempSubdirectory("nagwag-probe-").FullName;

    /// <summary>Takes the folder away.</summary>
    [TearDown]
    public void TakeTheFolderAway() => Directory.Delete(_folder, true);

    /// <summary>
    /// A good file is its temperature, at 12 bits and at 10, below zero, at both ends of what the probe can measure,
    /// at a true 0 °C, 25 °C and 85 °C, and whatever its seventh byte is.
    /// </summary>
    [TestCase(Good, "57", "23125", 23.125)]
    [TestCase("ec ff 4b 46 7f ff 04 10 f4", "f4", "-1250", -1.25)]
    [TestCase("70 01 4b 46 3f ff 10 10 01", "01", "23000", 23.0)]
    [TestCase("90 fc 4b 46 7f ff 10 10 ee", "ee", "-55000", -55.0)]
    [TestCase("d0 07 4b 46 7f ff 10 10 55", "55", "125000", 125.0)]
    [TestCase("00 00 4b 46 7f ff 10 10 69", "69", "0", 0.0)]
    [TestCase("50 05 4b 46 7f ff 10 10 bd", "bd", "85000", 85.0)]
    [TestCase("90 01 4b 46 7f ff 10 10 92", "92", "25000", 25.0)]
    [TestCase("72 01 4b 46 7f ff 0c 10 c6", "c6", "23125", 23.125)]
    public async Task AGoodFile_IsATemperature(string bytes, string crc, string millidegrees, double celsius)
    {
        Put(Id, FileOf(bytes, crc, "YES", millidegrees));

        Assert.That(await ReadAsync(Id), Is.EqualTo(new TemperatureReading(celsius)));
    }

    /// <summary>
    /// A file that isn't two whole lines, whose check failed, or that has no number in it is refused, and one cut short
    /// in the middle of its number too, since half a number reads as cool.
    /// </summary>
    [TestCase(GoodFirstLine, TestName = "ABadFile_FailsItsCheck(one line)")]
    [TestCase($"{GoodFirstLine}{GoodSecondLine}{GoodSecondLine}", TestName = "ABadFile_FailsItsCheck(three lines)")]
    [TestCase($"{Good} : crc=56 NO\n{GoodSecondLine}", TestName = "ABadFile_FailsItsCheck(a NO)")]
    [TestCase($"{GoodFirstLine}{Good} t=warm\n", TestName = "ABadFile_FailsItsCheck(no number)")]
    [TestCase($"{GoodFirstLine}{Good} t=\n", TestName = "ABadFile_FailsItsCheck(nothing after t=)")]
    [TestCase($"{GoodFirstLine}{Good} 23125\n", TestName = "ABadFile_FailsItsCheck(no t=)")]
    [TestCase($"{GoodFirstLine}{Good} t=23", TestName = "ABadFile_FailsItsCheck(cut short)")]
    [TestCase($"72 01 : crc=57 YES\n{GoodSecondLine}", TestName = "ABadFile_FailsItsCheck(too few bytes)")]
    [TestCase($"zz 01 4b 46 7f ff 0e 10 57 : crc=57 YES\n{GoodSecondLine}",
        TestName = "ABadFile_FailsItsCheck(a byte that is none)")]
    public async Task ABadFile_FailsItsCheck(string text)
    {
        Put(Id, text);

        Assert.That(await ReadAsync(Id), Is.EqualTo(new TemperatureReading(TemperatureFault.CheckFailed)));
    }

    /// <summary>A temperature one degree past either end of what the probe can measure is refused as that.</summary>
    [TestCase("80 fc 4b 46 7f ff 10 10 ba", "ba", "-56000")]
    [TestCase("e0 07 4b 46 7f ff 10 10 a9", "a9", "126000")]
    public async Task ATemperatureTheProbeCantMeasure_IsRefused(string bytes, string crc, string millidegrees)
    {
        Put(Id, FileOf(bytes, crc, "YES", millidegrees));

        Assert.That(await ReadAsync(Id), Is.EqualTo(new TemperatureReading(TemperatureFault.OutOfRange)));
    }

    /// <summary>
    /// A line that stays at one level is a dead line: all zeros, which pass the kernel's check and would read as a cool
    /// 0 °C, and all ones, which don't pass it.
    /// </summary>
    // The Pi's kernel leaves the file empty where another might write the ones, or a NO. Both are refused all the same.
    [TestCase("00 00 00 00 00 00 00 00 00", "00", "YES", "0")]
    [TestCase("ff ff ff ff ff ff ff ff ff", "c9", "NO", "-15")]
    public async Task ADeadLine_IsRefused_WhateverItsCheckSays(string bytes, string crc, string verdict, string value)
    {
        Put(Id, FileOf(bytes, crc, verdict, value));

        Assert.That(await ReadAsync(Id), Is.EqualTo(new TemperatureReading(TemperatureFault.LineDead)));
    }

    /// <summary>
    /// A copy whose fixed bytes aren't a genuine probe's is refused, however good its check and its temperature look.
    /// </summary>
    // A real copy sent the first of these, as its owner posted it.
    [TestCase("90 01 55 05 7f a5 a5 66 b4", "b4", "25000")]
    [TestCase("72 01 4b 46 7f 7e 0e 10 9e", "9e", "23125")]
    [TestCase("72 01 4b 46 7f ff 0e 66 72", "72", "23125")]
    public async Task ACopysFixedBytes_AreRefused(string bytes, string crc, string millidegrees)
    {
        Put(Id, FileOf(bytes, crc, "YES", millidegrees));

        Assert.That(await ReadAsync(Id), Is.EqualTo(new TemperatureReading(TemperatureFault.FixedBytesWrong)));
    }

    /// <summary>
    /// The 85 °C a probe holds from power on is refused, at 12 bits and at 10, where its fifth byte and its last are
    /// others.
    /// </summary>
    [TestCase("50 05 4b 46 7f ff 0c 10 1c", "1c")]
    [TestCase("50 05 4b 46 3f ff 0c 10 fc", "fc")]
    public async Task ThePowerOnValue_IsRefused(string bytes, string crc)
    {
        Put(Id, FileOf(bytes, crc, "YES", "85000"));

        Assert.That(await ReadAsync(Id), Is.EqualTo(new TemperatureReading(TemperatureFault.PowerOnValue)));
    }

    /// <summary>
    /// An empty file is no answer: the Pi's kernel gives one while it still lists a probe that was pulled out.
    /// </summary>
    [Test]
    public async Task AnEmptyFile_IsNoAnswer()
    {
        Put(Id, "");

        Assert.That(await ReadAsync(Id), Is.EqualTo(new TemperatureReading(TemperatureFault.ProbeMissing)));
    }

    /// <summary>A probe the kernel doesn't list, or whose file is gone, is missing, and nothing is thrown.</summary>
    [Test]
    public async Task AProbeThatIsntThere_IsMissing([Values] bool hasAFolder)
    {
        if (hasAFolder) Directory.CreateDirectory(Path.Combine(_folder, Id));

        Assert.That(await ReadAsync(Id), Is.EqualTo(new TemperatureReading(TemperatureFault.ProbeMissing)));
    }

    /// <summary>With two probes listed, each id gives its own temperature.</summary>
    [Test]
    public async Task EachProbe_ReadsItsOwnFile()
    {
        Put(Id, FileOf(Good, "57", "YES", "23125"));
        Put(OtherId, FileOf("f0 01 4b 46 7f ff 10 10 73", "73", "YES", "31000"));

        Assert.That((await ReadAsync(Id), await ReadAsync(OtherId)),
            Is.EqualTo((new TemperatureReading(23.125), new TemperatureReading(31.0))));
    }

    /// <summary>The real probe's file is the one the kernel keeps for its id.</summary>
    [Test]
    public async Task AProbesFile_IsTheKernelsOwn()
    {
        var asked = new List<string>();
        var probe = new OneWireTemperatureProbe(OneWireTemperatureProbe.KernelFolder, Id, path =>
        {
            asked.Add(path);
            return "";
        });

        await probe.ReadAsync(CancellationToken.None);

        Assert.That(asked, Is.EqualTo(new[] { $"/sys/bus/w1/devices/{Id}/w1_slave" }));
    }

    /// <summary>
    /// Anything but "28-" and twelve lowercase hex digits is refused as the reader is made, a way out of the folder
    /// that is just as long too, so it never becomes a path.
    /// </summary>
    [TestCase("../28-0123456789ab")]
    [TestCase("28-../../../etc")]
    [TestCase("28-01234/6789ab")]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("28-")]
    [TestCase("28-0123456789a")]
    [TestCase("28-0123456789abc")]
    [TestCase("28-0123456789ab\n")]
    [TestCase("28-0123456789AB")]
    [TestCase("28-0123456789ag")]
    [TestCase("10-0123456789ab")]
    public void AnIdThatIsNone_NeverBecomesAPath(string id)
    {
        var asked = new List<string>();

        Assert.That(() => new OneWireTemperatureProbe(_folder, id, path =>
        {
            asked.Add(path);
            return "";
        }), Throws.ArgumentException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("id"));
        Assert.That(asked, Is.Empty);
    }

    /// <summary>
    /// A file that is there and can't be read is an answer too: the kernel may drop a probe while it is read, and may
    /// not let this program read it.
    /// </summary>
    [TestCase(typeof(IOException))]
    [TestCase(typeof(UnauthorizedAccessException))]
    public void AReadThatFails_IsAnAnswer_NeverAThrow(Type failure)
    {
        Put(Id, FileOf(Good, "57", "YES", "23125"));
        var probe = new OneWireTemperatureProbe(_folder, Id, _ => throw (Exception)Activator.CreateInstance(failure)!);
        TemperatureReading? reading = null;

        Assert.That(async () => reading = await probe.ReadAsync(CancellationToken.None), Throws.Nothing);
        Assert.That(reading, Is.EqualTo(new TemperatureReading(TemperatureFault.ProbeMissing)));
    }

    /// <summary>A read that was cancelled before it began ends as a cancellation, no fault of the probe's.</summary>
    [Test]
    public void ACancelledRead_EndsAsACancellation()
    {
        Put(Id, FileOf(Good, "57", "YES", "23125"));

        var read = Probe(Id).ReadAsync(new CancellationToken(true));

        Assert.That(read.IsCanceled, Is.True);
    }

    /// <summary>What the probe with this id answers now.</summary>
    private Task<TemperatureReading> ReadAsync(string id) => Probe(id).ReadAsync(CancellationToken.None);

    /// <summary>The probe with this id, in this test's folder.</summary>
    private OneWireTemperatureProbe Probe(string id) => new(_folder, id, File.ReadAllText);

    /// <summary>Puts this probe's file there with this in it, and the probe's folder first.</summary>
    private void Put(string id, string text)
    {
        string folder = Directory.CreateDirectory(Path.Combine(_folder, id)).FullName;
        File.WriteAllText(Path.Combine(folder, "w1_slave"), text);
    }

    /// <summary>A probe's file as the kernel writes it, from its nine bytes and what the kernel made of them.</summary>
    private static string FileOf(string bytes, string crc, string verdict, string millidegrees) =>
        $"{bytes} : crc={crc} {verdict}\n{bytes} t={millidegrees}\n";
}
