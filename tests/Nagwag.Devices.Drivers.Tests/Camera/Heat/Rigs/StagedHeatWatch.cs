using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat.Rigs;

/// <summary>
/// A watch over the camera's heat as a test stages it: every 10 seconds it hands the rule one reading of the Pi's chip
/// and one look at the camera's power, and now and then a photo. Its time is only counted, so nothing waits.
/// </summary>
internal sealed class StagedHeatWatch
{
    /// <summary>A temperature at which either chip is cool.</summary>
    public const double Cool = 40;

    /// <summary>How long one round takes.</summary>
    public static readonly TimeSpan Round = TimeSpan.FromSeconds(10);

    /// <summary>The rule it asks.</summary>
    public HeatRule Rule { get; } = new(HeatLimits.Highest);

    /// <summary>What each look finds of the camera's power, which is off unless a test says otherwise.</summary>
    public CameraPowerStatus Power { get; set; } = CameraPowerStatus.Off;

    /// <summary>How long the watch has run.</summary>
    public TimeSpan Now { get; private set; }

    /// <summary>Lets the camera rest this long, and gives what the rule said in each round.</summary>
    public List<HeatStage?> Rest(TimeSpan length, double? pi = Cool) => Watch(length, pi, takesPhotos: false, null);

    /// <summary>Takes a photo in every round for this long, and gives what the rule said in each.</summary>
    public List<HeatStage?> Photograph(TimeSpan length, double? pi, double? camera) =>
        Watch(length, pi, takesPhotos: true, camera);

    /// <summary>Takes a single photo now, and gives what the rule says after it.</summary>
    public HeatStage? TakePhoto(double? camera)
    {
        Rule.WakeCamera(Now);
        return Rule.JudgeCamera(Now, camera);
    }

    /// <summary>Goes through this many rounds' time, each with a photo when it takes any.</summary>
    private List<HeatStage?> Watch(TimeSpan length, double? pi, bool takesPhotos, double? camera)
    {
        List<HeatStage?> said = [];
        for (var end = Now + length; Now < end;)
        {
            Now += Round;
            Rule.JudgePi(Now, pi);

            // The photo of the round before is over by now, and its program gone.
            Rule.TakeLook(Now, Power, isProgramGone: true);
            said.Add(takesPhotos ? TakePhoto(camera) : Rule.JudgeAt(Now));
        }

        return said;
    }
}
