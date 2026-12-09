namespace Nagwag.Devices.Drivers.InfraredLights.Loop;

/// <summary>
/// How long the safety loop has watched the lights, summed pass by pass. A trip's window is measured in it, never in
/// the wall clock, so time the loop slept through can't age a trip out sooner.
/// </summary>
public readonly record struct RunningTime(TimeSpan Total)
{
    /// <summary>The running time after one more pass, counting at most one period since the last one.</summary>
    public RunningTime After(TimeSpan sinceLastPass, TimeSpan period) =>
        new(Total + TimeSpan.FromTicks(Math.Clamp(sinceLastPass.Ticks, 0, period.Ticks)));

    /// <summary>Whether something that happened at an earlier running time is still inside this window.</summary>
    public bool Holds(RunningTime earlier, TimeSpan window) => Total - earlier.Total < window;
}
