using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Legs;

/// <summary>A photo that shows them, with what can be worked out from their box there.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record BoxPoint(DateTimeOffset At, ViewArea Area)
{
    /// <summary>From how close to the picture's edge a box is taken to be cut by it.</summary>
    private const double Edge = 0.01;

    /// <summary>The least share of the width that is a move at all.</summary>
    private const double LeastAcross = 0.03;

    /// <summary>The least share of their own width that is one, since the box of somebody close shivers more.</summary>
    private const double LeastOfOwnWidth = 0.25;

    /// <summary>How much larger a box gets when they came nearer, and the other way round.</summary>
    private const double LeastGrowth = 1.14;

    /// <summary>
    /// How far the feet move along with that. Who bends or sits down gets a lower box, and their feet stay.
    /// </summary>
    private const double LeastOfFeet = 0.01;

    /// <summary>How long nobody may be seen and still be taken for the same one.</summary>
    private static readonly TimeSpan LongestUnseen = TimeSpan.FromSeconds(20);

    /// <summary>The middle of the box, from 0 at the left.</summary>
    public double Middle => Area.Left + Area.Width / 2;

    /// <summary>The middle in whole percent.</summary>
    public int Percent => (int)Math.Round(Middle * 100);

    /// <summary>Where the feet are, from 0 at the top.</summary>
    public double Feet => Area.Top + Area.Height;

    /// <summary>Whether the box ends at the left edge.</summary>
    public bool IsAtLeft => Area.Left <= Edge;

    /// <summary>Whether it ends at the right edge.</summary>
    public bool IsAtRight => Area.Left + Area.Width >= 1 - Edge;

    /// <summary>
    /// Whether an edge of the picture cuts it, so its size says nothing of how near they are. At a side that holds too:
    /// of whoever comes in, an arm is in view before the rest.
    /// </summary>
    public bool IsCut => Area.Top <= Edge || Feet >= 1 - Edge || IsAtLeft || IsAtRight;

    /// <summary>Which way across they went from here to there.</summary>
    public MoveAcross FindAcross(BoxPoint next)
    {
        var far = next.Middle - Middle;
        if (Math.Abs(far) < Math.Max(LeastAcross, LeastOfOwnWidth * Math.Max(Area.Width, next.Area.Width)))
            return MoveAcross.None;

        return far > 0 ? MoveAcross.Right : MoveAcross.Left;
    }

    /// <summary>Whether they came nearer or went further from here to there.</summary>
    public MoveDepth FindDepth(BoxPoint next)
    {
        if (IsCut || next.IsCut) return MoveDepth.None;

        var down = next.Feet - Feet;
        if (next.Area.Height >= Area.Height * LeastGrowth && down >= LeastOfFeet) return MoveDepth.Nearer;

        return next.Area.Height * LeastGrowth <= Area.Height && down <= -LeastOfFeet
            ? MoveDepth.Further
            : MoveDepth.None;
    }

    /// <summary>
    /// Whether the time or the way between the two is too long to say that both are the same one. Nobody walks past
    /// a camera at more than about a sixth of the picture a second, unless they are close to it.
    /// </summary>
    public bool IsTooFarFrom(BoxPoint next)
    {
        var time = next.At - At;
        var reach = 0.15 + 0.15 * time.TotalSeconds + Math.Max(Area.Width, next.Area.Width);
        return time > LongestUnseen || Math.Abs(next.Middle - Middle) > reach;
    }
}
