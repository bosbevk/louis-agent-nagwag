using Nagwag.Devices.Drivers.Board.Heat.Hardware;

namespace Nagwag.Devices.Drivers.Tests.Board.Heat.Rigs;

/// <summary>
/// A thermometer of the Pi's as a test handles it: it shows a temperature, refuses, fails or hangs, whichever one it
/// is.
/// </summary>
public interface IPiThermometerRig : IDisposable
{
    /// <summary>The thermometer under test.</summary>
    IPiThermometer Thermometer { get; }

    /// <summary>How many reads have reached the thermometer, one that hangs included.</summary>
    int StartedReads { get; }

    /// <summary>How many reads have come back from it.</summary>
    int AnsweredReads { get; }

    /// <summary>Makes it say this temperature from now on.</summary>
    void Show(double celsius);

    /// <summary>Makes it unreadable from now on, as a thermometer that is gone is.</summary>
    void Refuse();

    /// <summary>Makes every read throw, as none should, until it shows a temperature or refuses.</summary>
    void FailReads();

    /// <summary>Makes the next read hang until it is let go. The task is done once that read is in.</summary>
    Task HangNextRead();

    /// <summary>Lets the read that hangs go on, if one does.</summary>
    void LetGo();
}
