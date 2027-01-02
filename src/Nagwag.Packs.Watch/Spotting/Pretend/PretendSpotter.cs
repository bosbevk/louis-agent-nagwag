using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Spotting.Pretend;

/// <summary>
/// A spotter with no model behind it, which finds the boxes a test gives it. A test can make it slow, failing or deaf
/// to being stopped, and read which photos it was asked about.
/// </summary>
/// <remarks>
/// Fowler's fake: a working object that takes a shortcut, here boxes set by hand instead of a model. It keeps the
/// spotter's interface, so everything that asks for one runs with no model file and no runtime.
/// </remarks>
public sealed class PretendSpotter(TimeProvider clock) : ISpotter
{
    /// <summary>How many of the photos it was asked about it keeps the numbers of, the latest ones.</summary>
    public const int MostKept = 100;

    private readonly Lock _gate = new();
    private readonly List<long> _asked = [];
    private int _forgotten;

    /// <summary>What it finds. At first that is nothing.</summary>
    public IReadOnlyList<SpottedBox> Boxes { get; set; } = [];

    /// <summary>The vehicles it finds. At first it looks for none.</summary>
    public IReadOnlyList<SpottedBox>? Vehicles { get; set; }

    /// <summary>The things it is fairly sure of. At first there are none.</summary>
    public IReadOnlyList<SpottedThing> Things { get; set; } = [];

    /// <summary>Whether it says that something faint calls for a look. At first it doesn't.</summary>
    public bool CallsForALook { get; set; }

    /// <summary>The places it says it went through. At first that is the whole view, however small a box.</summary>
    public IReadOnlyList<LookedPlace> Looked { get; set; } = [new LookedPlace(new ViewArea(0, 0, 1, 1), LeastWidth: 0)];

    /// <summary>How many times it was told to forget what earlier photos showed.</summary>
    public int Forgotten => Volatile.Read(ref _forgotten);

    /// <summary>How long one look takes, or fails after. At first that is no time at all.</summary>
    public TimeSpan TakesToLook { get; set; }

    /// <summary>What a look throws instead of answering, or none when it answers.</summary>
    public Exception? Failure { get; set; }

    /// <summary>Whether a look goes on when told to stop, as one inside a native library may.</summary>
    public bool IgnoresStop { get; set; }

    /// <summary>
    /// The numbers of the latest photos it was asked about, at most <see cref="MostKept"/>, in order, as a copy. It
    /// keeps no picture.
    /// </summary>
    public IReadOnlyList<long> Asked
    {
        get
        {
            lock (_gate)
                return [.. _asked];
        }
    }

    /// <inheritdoc />
    public async Task<SpotterAnswer> LookAsync(PhotoToSpot photo, CancellationToken cancellationToken)
    {
        // Kept before anything can end the look, so a caller that should not have asked is found out.
        Keep(photo.Number);

        await Task.Delay(TakesToLook, clock, IgnoresStop ? CancellationToken.None : cancellationToken);

        if (Failure is { } failure)
            throw failure;

        return new Spotted(photo.Number, photo.TakenAt, Boxes, CallsForALook, photo.Care, Looked)
        { Vehicles = Vehicles, Things = Things };
    }

    /// <inheritdoc />
    public void Forget() => Interlocked.Increment(ref _forgotten);

    /// <summary>Adds one photo's number to the list, and lets the oldest go when the list is full.</summary>
    private void Keep(long number)
    {
        lock (_gate)
        {
            if (_asked.Count == MostKept)
                _asked.RemoveAt(0);

            _asked.Add(number);
        }
    }
}
