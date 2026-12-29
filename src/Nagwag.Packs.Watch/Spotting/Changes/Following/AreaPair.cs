using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Packs.Watch.Spotting.Changes.Following;

/// <summary>Two places in the view, and how they lie to each other.</summary>
internal readonly record struct AreaPair(ViewArea One, ViewArea Other)
{
    /// <summary>Whether they cover anything together.</summary>
    public bool Touch => Shared > 0;

    /// <summary>The share of all they cover that both cover: 0 when they lie apart, 1 for the same place.</summary>
    public double Alike => Shared / (SizeOf(One) + SizeOf(Other) - Shared);

    /// <summary>The share of the smaller one that lies in the larger.</summary>
    public double Hidden => Shared / Math.Min(SizeOf(One), SizeOf(Other));

    /// <summary>The way between them: how far their middles are apart, and how much their sides differ.</summary>
    public double Way =>
        Math.Abs(One.Left + One.Width / 2 - Other.Left - Other.Width / 2) +
        Math.Abs(One.Top + One.Height / 2 - Other.Top - Other.Height / 2) +
        (Math.Abs(One.Width - Other.Width) + Math.Abs(One.Height - Other.Height)) / 2;

    /// <summary>How much both cover.</summary>
    private double Shared
    {
        get
        {
            var across = Math.Min(One.Left + One.Width, Other.Left + Other.Width) - Math.Max(One.Left, Other.Left);
            var down = Math.Min(One.Top + One.Height, Other.Top + Other.Height) - Math.Max(One.Top, Other.Top);
            return across <= 0 || down <= 0 ? 0 : across * down;
        }
    }

    /// <summary>How much of the view a place covers.</summary>
    private static double SizeOf(ViewArea place) => place.Width * place.Height;
}
