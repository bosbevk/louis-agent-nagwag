using Nagwag.Devices.Drivers.Presence.Hardware.Serial;

namespace Nagwag.Devices.Drivers.Tests.Presence.Hardware.Serial;

/// <summary>
/// The link over the serial port's stream: the bytes come as the stream gives them, its end and its failures pass
/// through as they are, and a close closes the port once and fails a read still waiting.
/// </summary>
public sealed class SerialRadarConnectionTests
{
    /// <summary>The bytes come in the order the stream gives them, however small the buffer.</summary>
    [Test]
    public async Task Reads_GiveTheStreamsBytesInOrder()
    {
        byte[] sent = [0xF4, 0xF3, 0xF2, 0xF1, 0x0D];
        await using var stream = new MemoryStream(sent);
        await using var connection = new SerialRadarConnection(stream, stream);
        var buffer = new byte[3];
        var arrived = new List<byte>();

        var first = await connection.ReadAsync(buffer, CancellationToken.None);
        arrived.AddRange(buffer[..first]);
        var second = await connection.ReadAsync(buffer, CancellationToken.None);
        arrived.AddRange(buffer[..second]);

        Assert.That(arrived, Is.EqualTo(sent));
    }

    /// <summary>A stream that has ended gives none, which the reader takes for the far end's close.</summary>
    [Test]
    public async Task AStreamAtItsEnd_GivesNone()
    {
        await using var stream = new MemoryStream([0x01]);
        await using var connection = new SerialRadarConnection(stream, stream);
        var buffer = new byte[8];

        var first = await connection.ReadAsync(buffer, CancellationToken.None);
        var atTheEnd = await connection.ReadAsync(buffer, CancellationToken.None);

        Assert.That((first, atTheEnd), Is.EqualTo((1, 0)));
    }

    /// <summary>A read the stream fails throws that same failure, so the reader notes what lost the link.</summary>
    [Test]
    public async Task AFailedRead_ThrowsTheStreamsOwnFailure()
    {
        var stream = new HeldStream();
        await using var connection = new SerialRadarConnection(stream, stream);
        var failure = new IOException();
        stream.Fail(failure);

        var thrown = Assert.CatchAsync(async () => await connection.ReadAsync(new byte[8], CancellationToken.None));

        Assert.That(thrown, Is.SameAs(failure));
    }

    /// <summary>A read waiting for bytes ends when its token is cancelled.</summary>
    [Test]
    public async Task AWaitingRead_EndsWhenItsTokenIsCancelled()
    {
        var stream = new HeldStream();
        await using var connection = new SerialRadarConnection(stream, stream);
        using var cancel = new CancellationTokenSource();

        var read = connection.ReadAsync(new byte[8], cancel.Token).AsTask();
        var endedBeforeTheCancel = read.IsCompleted;
        await cancel.CancelAsync();

        Assert.Multiple(() =>
        {
            Assert.That(endedBeforeTheCancel, Is.False, "the read waits for bytes");
            Assert.CatchAsync<OperationCanceledException>(async () => await read);
        });
    }

    /// <summary>Closing the link disposes the port once, however often it is asked.</summary>
    [Test]
    public async Task Closing_DisposesThePortOnce_EvenAskedTwice()
    {
        var stream = new HeldStream();
        var connection = new SerialRadarConnection(stream, stream);

        await connection.DisposeAsync();
        await connection.DisposeAsync();

        Assert.That(stream.Disposals, Is.EqualTo(1));
    }

    /// <summary>Closing the link fails a read still waiting, so a read that hangs can always be ended.</summary>
    [Test]
    public async Task Closing_FailsAReadStillWaiting()
    {
        var stream = new HeldStream();
        var connection = new SerialRadarConnection(stream, stream);

        var read = connection.ReadAsync(new byte[8], CancellationToken.None).AsTask();
        var endedBeforeTheClose = read.IsCompleted;
        await connection.DisposeAsync();

        Assert.Multiple(() =>
        {
            Assert.That(endedBeforeTheClose, Is.False, "the read waits for bytes");
            Assert.CatchAsync<ObjectDisposedException>(async () => await read);
        });
    }
}
