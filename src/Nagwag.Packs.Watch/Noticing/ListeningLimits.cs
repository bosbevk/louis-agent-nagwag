namespace Nagwag.Packs.Watch.Noticing;

/// <summary>How often the Eye is asked, how long an answer may take, and what the time between two means.</summary>
/// <param name="Every">The time from one ask to the next.</param>
/// <param name="Patience">How long one ask may take before it is given up.</param>
/// <param name="Silence">How long a sensor may go unheard before that is told, and how long its answer counts.</param>
/// <param name="Gap">The longest stretch between two readings of a sensor that isn't worth telling.</param>
/// <param name="RadarQuiet">How old the radar's last yes must be before its next one is a new movement.</param>
/// <param name="Together">How long after a movement began the other sensor still belongs to it.</param>
internal sealed record ListeningLimits(
    TimeSpan Every,
    TimeSpan Patience,
    TimeSpan Silence,
    TimeSpan Gap,
    TimeSpan RadarQuiet,
    TimeSpan Together)
{
    /// <summary>
    /// How old the motion sensor's last yes must be before it counts as noticing nothing, past the holes measured in
    /// it while somebody moves. The radar's is <see cref="RadarQuiet"/>.
    /// </summary>
    public TimeSpan MotionQuiet { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// The limits a program runs with. The motion sensor says yes for about 2.4 seconds to one movement, so an ask each
    /// second meets it at least twice. The radar can say no for some seconds in the middle of one.
    /// </summary>
    public static ListeningLimits Default { get; } = new(
        Every: TimeSpan.FromSeconds(1),
        Patience: TimeSpan.FromSeconds(2),
        Silence: TimeSpan.FromSeconds(5),
        Gap: TimeSpan.FromSeconds(2),
        RadarQuiet: TimeSpan.FromSeconds(10),
        Together: TimeSpan.FromSeconds(3));
}
