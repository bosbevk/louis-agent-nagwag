using System.Globalization;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench.Open.Holding;

/// <summary>
/// What whoever starts a run asks of the open camera: how long to hold it, and whether some of its pictures are kept.
/// </summary>
internal sealed record HoldRequest(TimeSpan Length, bool KeepsPictures)
{
    /// <summary>The variable that says how many minutes the camera is held open.</summary>
    internal const string MinutesVariable = "NAGWAG_BENCH_HOLD_MINUTES";

    /// <summary>The variable that asks for some of the pictures.</summary>
    internal const string PicturesVariable = "NAGWAG_BENCH_KEEP_PICTURES";

    /// <summary>What that variable holds when they are asked for.</summary>
    internal const string Yes = "yes";

    /// <summary>The shortest hold, long enough to see where the warmth goes.</summary>
    private const int FewestMinutes = 10;

    /// <summary>The longest.</summary>
    private const int MostMinutes = 60;

    /// <summary>The run's own, or none when nobody asked for a hold.</summary>
    public static HoldRequest? ForTheRun => From(Environment.GetEnvironmentVariable);

    /// <summary>
    /// What these variables ask for, or none when they name no minutes. Minutes that can't be held are refused, never
    /// taken for others.
    /// </summary>
    public static HoldRequest? From(Func<string, string?> readVariable)
    {
        string? given = readVariable(MinutesVariable);
        if (string.IsNullOrWhiteSpace(given)) return null;

        bool isWhole = int.TryParse(given, NumberStyles.None, CultureInfo.InvariantCulture, out int minutes);
        if (!isWhole || minutes is < FewestMinutes or > MostMinutes)
            throw new ArgumentException($"{MinutesVariable} takes {FewestMinutes} to {MostMinutes} whole minutes");

        return new HoldRequest(TimeSpan.FromMinutes(minutes), readVariable(PicturesVariable) == Yes);
    }
}
