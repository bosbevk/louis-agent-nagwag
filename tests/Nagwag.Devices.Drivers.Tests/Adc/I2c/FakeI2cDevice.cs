using System.Buffers.Binary;
using System.Device.I2c;

namespace Nagwag.Devices.Drivers.Tests.Adc.I2c;

/// <summary>
/// An ADS1115 with no bus beneath it, answering from its two registers as the maker's sheet says. It notes every call,
/// takes as many polls to convert as a test sets, and fails a call, answers another setup or holds a poll when asked.
/// </summary>
/// <seealso href="https://www.ti.com/lit/ds/symlink/ads1115.pdf">Texas Instruments, ADS1115 data sheet, SBAS444E</seealso>
internal sealed class FakeI2cDevice : I2cDevice
{
    private const byte ConfigRegister = 1;
    private const ushort NotConverting = 0x8000;

    private readonly Lock _gate = new();
    private readonly List<string> _calls = [];
    private readonly Dictionary<int, ushort> _codes = [];
    private ushort _config = 0x8583;
    private ushort _conversion;
    private int _busyPolls;
    private HeldPoll? _hold;

    /// <summary>How many polls answer that a conversion is still running before one says it is done.</summary>
    public int PollsWhileConverting { get; set; }

    /// <summary>What a poll answers in place of the setup it was given, while it is set.</summary>
    public ushort? OtherSetup { get; set; }

    /// <summary>What a write throws, once noted, while it is set.</summary>
    public Exception? WriteFailure { get; set; }

    /// <summary>What a read throws, once noted, while it is set.</summary>
    public Exception? ReadFailure { get; set; }

    /// <summary>How many times it was closed.</summary>
    public int Closings { get; private set; }

    /// <summary>Every call so far, with its bytes, in order.</summary>
    public IReadOnlyList<string> Calls
    {
        get
        {
            lock (_gate) return [.. _calls];
        }
    }

    /// <summary>The bus and address of the first motor kit's chip.</summary>
    public override I2cConnectionSettings ConnectionSettings => new(1, 0x48);

    /// <summary>Sets the code one input converts to, by the number on its pin.</summary>
    public void SetCode(int input, ushort code) => _codes[input] = code;

    /// <summary>Holds the next poll until it is let go, another call breaks in, or this long has passed.</summary>
    public HeldPoll HoldTheNextPoll(TimeSpan atMost)
    {
        lock (_gate) return _hold = new HeldPoll(atMost);
    }

    /// <summary>Notes the write, then takes the setup and starts the conversion it asks for.</summary>
    public override void Write(ReadOnlySpan<byte> buffer)
    {
        Note($"write {Convert.ToHexString(buffer)}");
        if (WriteFailure is not null) throw WriteFailure;

        lock (_gate)
        {
            _config = BinaryPrimitives.ReadUInt16BigEndian(buffer[1..]);
            // The bits that pick an input against ground count from 4 for the first.
            _conversion = _codes.GetValueOrDefault(((_config >> 12) & 0b111) - 4);
            _busyPolls = PollsWhileConverting;
        }
    }

    /// <summary>Notes the read, waits out a hold, then answers the register that was asked for.</summary>
    public override void WriteRead(ReadOnlySpan<byte> writeBuffer, Span<byte> readBuffer)
    {
        Note($"read {readBuffer.Length} from {Convert.ToHexString(writeBuffer)}");
        if (ReadFailure is not null) throw ReadFailure;

        bool isPoll = writeBuffer[0] == ConfigRegister;
        if (isPoll) TakeTheHold()?.WaitItOut();

        BinaryPrimitives.WriteUInt16BigEndian(readBuffer, isPoll ? Poll() : _conversion);
    }

    /// <summary>A read with no register named, which nothing here asks for.</summary>
    public override void Read(Span<byte> buffer) => throw new NotSupportedException();

    /// <summary>Counts the closing.</summary>
    protected override void Dispose(bool disposing) => Closings++;

    /// <summary>Keeps the call, and lets a held poll go on, since this call has broken in on it.</summary>
    private void Note(string call)
    {
        lock (_gate)
        {
            _calls.Add(call);
            _hold?.BrokenInOn();
        }
    }

    /// <summary>The setup, with its top bit clear while the conversion still runs.</summary>
    private ushort Poll()
    {
        lock (_gate)
        {
            if (OtherSetup is { } other) return other;

            return _busyPolls-- > 0 ? (ushort)(_config & ~NotConverting) : (ushort)(_config | NotConverting);
        }
    }

    /// <summary>The hold meant for this poll, if any, marked as reached.</summary>
    private HeldPoll? TakeTheHold()
    {
        lock (_gate) return _hold is { } hold && hold.TryReach() ? hold : null;
    }

    /// <summary>One poll a test holds: when the chip's reader has reached it, and how it is let go.</summary>
    internal sealed class HeldPoll(TimeSpan atMost)
    {
        private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _letGo = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Ends once a reader is held here.</summary>
        public Task Reached => _reached.Task;

        /// <summary>Lets the reader go on.</summary>
        public void LetGo() => _letGo.TrySetResult();

        /// <summary>Lets a reader held here go on, once one is.</summary>
        internal void BrokenInOn()
        {
            if (Reached.IsCompleted) LetGo();
        }

        /// <summary>Marks a reader as held here; only the first is.</summary>
        internal bool TryReach() => _reached.TrySetResult();

        /// <summary>Blocks the reader's thread, as a bus that has stopped does.</summary>
        internal void WaitItOut() => _letGo.Task.Wait(atMost);
    }
}
