using System.Buffers.Binary;
using System.Device.I2c;

namespace Nagwag.Devices.Drivers.Adc.I2c;

/// <summary>
/// The angle chip, an ADS1115 on the board's I2C bus, which turns one wire's voltage at a time into a number. Whatever
/// it can't answer for throws, and the next read tries again.
/// </summary>
/// <remarks>
/// Adapter, with lazy initialisation. The library's device is fitted to our own voltage input, so no driver sees the
/// bus or the chip. The bus is opened by the first conversion, not with the chip, because opening it fails on a board
/// that can't reach it, and that must cost the head its angles and never stop the program that holds the chip.
/// </remarks>
/// <seealso href="https://www.ti.com/lit/ds/symlink/ads1115.pdf">Texas Instruments, ADS1115 data sheet, SBAS444E</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class Ads1115 : IDisposable
{
    /// <summary>The register a conversion's answer is read from, and the one its setup is written to.</summary>
    private const byte ConversionRegister = 0, SetupRegister = 1;

    /// <summary>The setup's top bit: written, it starts a conversion; read, it says none is running.</summary>
    private const ushort StartOrDone = 0x8000;

    /// <summary>The setup's bits that pick an input against ground, with the first input in them.</summary>
    private const ushort FirstInput = 0b100 << InputShift;

    /// <summary>Where the setup's bits for the input start.</summary>
    private const int InputShift = 12;

    /// <summary>
    /// The rest of the setup, the same for every input: a range of 4.096 V each way, one conversion and then rest, 860
    /// of them a second, and the chip's alert pin off.
    /// </summary>
    private const ushort RangeModeAndRate = 0x03E3;

    /// <summary>The setup's bits that say what an answer means: its input, its range and its mode.</summary>
    private const ushort MeaningBits = 0x7F00;

    /// <summary>One step of the answer, in that range.</summary>
    private const double VoltsPerStep = 0.000125;

    /// <summary>How often the chip is asked whether it is done before it counts as stuck.</summary>
    private const int MostPolls = 3;

    /// <summary>
    /// One conversion's time, 1/860 s and the tenth the chip may be slow, which is about 1.3 ms: a sleep drops any part
    /// of a millisecond, so it is the next whole one.
    /// </summary>
    private static readonly TimeSpan ConversionTime = TimeSpan.FromMilliseconds(2);

    private readonly Func<I2cDevice> _openDevice;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private I2cDevice? _device;
    private volatile bool _disposed;

    /// <summary>
    /// Whether the last conversion was seen to end; until one is, the chip may still be busy with it. One a dead
    /// program left is long over by the first read.
    /// </summary>
    // Only whoever holds the gate reads or sets it.
    private bool _sawLastOneEnd = true;

    /// <summary>The chip on the device this opens, opened by the first read.</summary>
    internal Ads1115(Func<I2cDevice> openDevice) => _openDevice = openDevice;

    /// <summary>The chip at this address on this one of the board's own buses.</summary>
    public static Ads1115 Create(int busId, int address) =>
        new(() => I2cDevice.Create(new I2cConnectionSettings(busId, address)));

    /// <summary>One of the chip's inputs, to be read as a wire of its own.</summary>
    public IVoltageInput Input(AdcChannel channel)
    {
        if (!Enum.IsDefined(channel)) throw new ArgumentOutOfRangeException(nameof(channel));

        return new Wire(this, channel);
    }

    /// <summary>
    /// Lets the chip go and closes its bus. While a conversion still hangs it returns at once and closes nothing.
    /// </summary>
    public void Dispose()
    {
        _disposed = true;
        // A conversion holds the gate, and a bus closed under it could be another file by the time it goes on.
        if (!_gate.Wait(0)) return;

        try
        {
            _device?.Dispose();
            _device = null;
        }
        finally
        {
            // Whoever was waiting its turn gets it, and is refused, where a gate taken away would leave it waiting.
            _gate.Release();
        }
    }

    /// <summary>Reads one input when its turn comes. Its caller may give up only until the conversion starts.</summary>
    private async Task<double> ReadVoltsAsync(AdcChannel channel, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        await _gate.WaitAsync(cancellationToken);
        try
        {
            // The conversion blocks a thread, so it never runs on its caller's. The bus can't be stopped halfway, so
            // this waits for its real end, whoever has left, and only then is the chip free for the next.
            return await Task.Run(() => Convert(channel), cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Converts this input, and gives its answer only when it is surely this input's.</summary>
    private double Convert(AdcChannel channel)
    {
        // The chip may have been let go while this one waited its turn.
        ObjectDisposedException.ThrowIf(_disposed, this);
        // A bus that can't be opened throws and stays unopened, so the next conversion opens it again.
        _device ??= _openDevice();

        ushort setup = (ushort)(StartOrDone | FirstInput | ((int)channel << InputShift) | RangeModeAndRate);
        // A start does nothing while an older conversion runs, and that one's answer could then pass for this wire's.
        // So when the last one wasn't seen to end, this wire is converted twice and only the second answer counts.
        if (!_sawLastOneEnd) RunToItsEnd(_device, setup);
        RunToItsEnd(_device, setup);

        short code = (short)Read(_device, ConversionRegister);
        // A chip that lost its power since it was done has cleared its answer, which would read as 0 V.
        ThrowIfAnother(Read(_device, SetupRegister), setup);
        return VoltsOf(code);
    }

    /// <summary>Starts one conversion and sees it end, or throws.</summary>
    private void RunToItsEnd(I2cDevice device, ushort setup)
    {
        // Before the write, because one that fails may still have started the chip.
        _sawLastOneEnd = false;
        Span<byte> start = [SetupRegister, 0, 0];
        BinaryPrimitives.WriteUInt16BigEndian(start[1..], setup);
        device.Write(start);
        Thread.Sleep(ConversionTime);

        WaitUntilDone(device, setup);
        _sawLastOneEnd = true;
    }

    /// <summary>Asks the chip whether it is done, a few times and no more.</summary>
    private static void WaitUntilDone(I2cDevice device, ushort setup)
    {
        for (int poll = 0; poll < MostPolls; poll++)
        {
            ushort now = Read(device, SetupRegister);
            ThrowIfAnother(now, setup);
            if ((now & StartOrDone) != 0) return;
        }

        throw new IOException();
    }

    /// <summary>
    /// Refuses a chip that no longer has the setup it was given, as after a reset: its answer isn't this wire's.
    /// </summary>
    private static void ThrowIfAnother(ushort now, ushort setup)
    {
        if ((now & MeaningBits) != (setup & MeaningBits)) throw new IOException();
    }

    /// <summary>The volts this code stands for. The lowest and highest say only that the wire is past them.</summary>
    private static double VoltsOf(short code) =>
        code is short.MinValue or short.MaxValue ? throw new IOException() : code * VoltsPerStep;

    /// <summary>What one of the chip's registers holds now.</summary>
    private static ushort Read(I2cDevice device, byte register)
    {
        Span<byte> value = stackalloc byte[sizeof(ushort)];
        device.WriteRead([register], value);
        return BinaryPrimitives.ReadUInt16BigEndian(value);
    }

    /// <summary>One of the chip's inputs, read through the chip all of them share.</summary>
    private sealed class Wire(Ads1115 chip, AdcChannel channel) : IVoltageInput
    {
        /// <inheritdoc />
        public Task<double> ReadVoltsAsync(CancellationToken cancellationToken) =>
            chip.ReadVoltsAsync(channel, cancellationToken);
    }
}
