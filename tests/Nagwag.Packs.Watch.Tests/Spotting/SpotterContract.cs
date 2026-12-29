using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;

namespace Nagwag.Packs.Watch.Tests.Spotting;

/// <summary>What every spotter does, whatever looks under it.</summary>
public abstract class SpotterContract
{
    /// <summary>How long a call that should end may take before the test gives up on it, in real time.</summary>
    internal static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>When the photos of the tests were taken.</summary>
    internal static readonly DateTimeOffset Taken = new(2026, 12, 29, 20, 0, 0, TimeSpan.Zero);

    /// <summary>The spotter under test, ready to look.</summary>
    protected abstract ISpotter MakeSpotter();

    /// <summary>A whole photo with this number. No spotter of the tests reads its bytes.</summary>
    internal static PhotoToSpot Photo(long number) =>
        new(number, new PictureToRead(new byte[] { 1 }, Strip: null), Taken);

    /// <summary>The answer says which photo it is of.</summary>
    [Test]
    public async Task AnAnswer_CarriesItsPhotosNumberAndTime()
    {
        var spotter = MakeSpotter();

        var answer = await spotter.LookAsync(Photo(42), CancellationToken.None).WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(answer.Number, Is.EqualTo(42));
            Assert.That(answer.TakenAt, Is.EqualTo(Taken));
        });
    }

    /// <summary>The answer says how much of the photo was gone through, which is what the caller asked for.</summary>
    [TestCase(SpotterCare.AllPieces)]
    [TestCase(SpotterCare.NextPiece)]
    public async Task AnAnswer_SaysWithWhatCareItLooked(SpotterCare care)
    {
        var spotter = MakeSpotter();
        var photo = new PhotoToSpot(7, new PictureToRead(new byte[] { 1 }, Strip: null), Taken, care);

        var answer = await spotter.LookAsync(photo, CancellationToken.None).WaitAsync(Patience);

        Assert.That(answer, Is.InstanceOf<Spotted>().With.Property(nameof(Spotted.Care)).EqualTo(care));
    }

    /// <summary>A caller who has left hears a cancel, never an answer it could count.</summary>
    [Test]
    public void ACallerWhoLeft_GetsACancel_NotAnAnswer()
    {
        var spotter = MakeSpotter();
        var left = new CancellationToken(canceled: true);

        Assert.That(
            async () => await spotter.LookAsync(Photo(1), left).WaitAsync(Patience),
            Throws.InstanceOf<OperationCanceledException>());
    }
}
