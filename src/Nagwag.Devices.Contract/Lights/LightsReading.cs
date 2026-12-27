using Nagwag.Devices.Contract.Measuring;

namespace Nagwag.Devices.Contract.Lights;

/// <summary>What the lights' hardware reads at one moment: the current it draws and the board's temperature.</summary>
public sealed record LightsReading(Measurement CurrentAmps, Measurement BoardCelsius)
{
    /// <summary>Whether every reading protection needs was taken.</summary>
    public bool IsComplete => CurrentAmps.IsMeasured && BoardCelsius.IsMeasured;
}
