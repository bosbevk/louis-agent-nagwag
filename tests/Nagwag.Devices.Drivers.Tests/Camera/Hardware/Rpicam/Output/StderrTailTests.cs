using System.Text;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Output;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Output;

/// <summary>
/// The utility's errors are read to their end and counted, keeping only the end, where its failure is named.
/// </summary>
public sealed class StderrTailTests
{
    /// <summary>A flood far longer than what is kept leaves only its last bytes, with every byte counted.</summary>
    [Test]
    public async Task AFlood_KeepsOnlyItsEnd_AndCountsEveryByte()
    {
        string flood = $"{new string('x', 100_000)}ERROR: *** the end ***";
        using var errors = new MemoryStream(Encoding.UTF8.GetBytes(flood));

        var tail = await StderrTail.DrainAsync(errors, 16, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(tail.Text, Is.EqualTo(flood[^16..]));
            Assert.That(tail.Count, Is.EqualTo(flood.Length));
            Assert.That(errors.Position, Is.EqualTo(flood.Length));
        });
    }

    /// <summary>Errors shorter than what is kept are kept whole.</summary>
    [Test]
    public async Task ShortErrors_AreKeptWhole()
    {
        using var errors = new MemoryStream(Encoding.UTF8.GetBytes("ERROR: *** short ***"));

        var tail = await StderrTail.DrainAsync(errors, 1024, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(tail.Text, Is.EqualTo("ERROR: *** short ***"));
            Assert.That(tail.Count, Is.EqualTo(20));
        });
    }
}
