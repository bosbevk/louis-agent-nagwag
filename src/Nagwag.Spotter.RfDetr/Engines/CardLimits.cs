namespace Nagwag.Spotter.RfDetr.Engines;

/// <summary>How long the graphics card gets, and when it is tried again after it stopped.</summary>
internal sealed record CardLimits
{
    /// <summary>The limits the spotter goes by.</summary>
    public static CardLimits Default { get; } = new();

    /// <summary>The longest it may take over one photo, so the processor has time left for the same one.</summary>
    public TimeSpan LongestLook { get; init; } = TimeSpan.FromSeconds(0.6);

    /// <summary>The longest the first start is waited for, within the time that making a spotter gets.</summary>
    public TimeSpan LongestStart { get; init; } = TimeSpan.FromSeconds(20);

    /// <summary>How long after it stopped it is first tried again.</summary>
    public TimeSpan FirstPause { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>How long after each later try the next one starts.</summary>
    public TimeSpan LaterPause { get; init; } = TimeSpan.FromMinutes(1);
}
