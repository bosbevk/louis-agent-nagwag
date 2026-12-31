using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;

namespace Nagwag.Packs.Watch.Testing.Spotting;

/// <summary>
/// What every spotter does, whatever looks under it. Each check takes a spotter that is ready to look and a picture it
/// can read.
/// </summary>
public static class SpotterContract
{
    /// <summary>Every check a spotter must pass, each a case under its own name.</summary>
    public static IEnumerable<TestCaseData> Cases =>
    [
        new TestCaseData<Func<ISpotter, PictureToRead, Task>>(AnAnswer_CarriesItsPhotosNumberAndTime)
            .SetName(nameof(AnAnswer_CarriesItsPhotosNumberAndTime)),
        new TestCaseData<Func<ISpotter, PictureToRead, Task>>(AnAnswerToAllPieces_SaysSo)
            .SetName(nameof(AnAnswerToAllPieces_SaysSo)),
        new TestCaseData<Func<ISpotter, PictureToRead, Task>>(AnAnswerToTheNextPiece_SaysSo)
            .SetName(nameof(AnAnswerToTheNextPiece_SaysSo)),
        new TestCaseData<Func<ISpotter, PictureToRead, Task>>(ACallerWhoLeft_GetsACancel_NotAnAnswer)
            .SetName(nameof(ACallerWhoLeft_GetsACancel_NotAnAnswer)),
        new TestCaseData<Func<ISpotter, PictureToRead, Task>>(AfterForgetting_ItStillLooks)
            .SetName(nameof(AfterForgetting_ItStillLooks))
    ];

    /// <summary>The answer says which photo it is of.</summary>
    public static async Task AnAnswer_CarriesItsPhotosNumberAndTime(ISpotter spotter, PictureToRead picture)
    {
        var answer = await LookAsync(spotter, new PhotoToSpot(42, picture, SpotterPhotos.Taken));

        Assert.Multiple(() =>
        {
            Assert.That(answer.Number, Is.EqualTo(42));
            Assert.That(answer.TakenAt, Is.EqualTo(SpotterPhotos.Taken));
        });
    }

    /// <summary>The answer to a look at every piece says that every piece was asked for.</summary>
    public static Task AnAnswerToAllPieces_SaysSo(ISpotter spotter, PictureToRead picture) =>
        SaysWithWhatCareAsync(spotter, picture, SpotterCare.AllPieces);

    /// <summary>The answer to a look at one piece says that only the next one was asked for.</summary>
    public static Task AnAnswerToTheNextPiece_SaysSo(ISpotter spotter, PictureToRead picture) =>
        SaysWithWhatCareAsync(spotter, picture, SpotterCare.NextPiece);

    /// <summary>A caller who has left hears a cancel, never an answer it could count.</summary>
    public static Task ACallerWhoLeft_GetsACancel_NotAnAnswer(ISpotter spotter, PictureToRead picture)
    {
        var left = new CancellationToken(canceled: true);

        Assert.That(
            async () => await spotter.LookAsync(new PhotoToSpot(1, picture, SpotterPhotos.Taken), left)
                .WaitAsync(SpotterPhotos.Patience),
            Throws.InstanceOf<OperationCanceledException>());
        return Task.CompletedTask;
    }

    /// <summary>Told to forget, before its first look and between two, it looks as before.</summary>
    public static async Task AfterForgetting_ItStillLooks(ISpotter spotter, PictureToRead picture)
    {
        for (var number = 1; number <= 2; number++)
        {
            spotter.Forget();
            var answer = await LookAsync(spotter, new PhotoToSpot(number, picture, SpotterPhotos.Taken));

            Assert.That(answer, Is.InstanceOf<Spotted>());
        }
    }

    /// <summary>One look that nothing calls off.</summary>
    private static Task<SpotterAnswer> LookAsync(ISpotter spotter, PhotoToSpot photo) =>
        spotter.LookAsync(photo, CancellationToken.None).WaitAsync(SpotterPhotos.Patience);

    /// <summary>The answer says how much of the photo was gone through, which is what the caller asked for.</summary>
    private static async Task SaysWithWhatCareAsync(ISpotter spotter, PictureToRead picture, SpotterCare care)
    {
        var answer = await LookAsync(spotter, new PhotoToSpot(7, picture, SpotterPhotos.Taken, care));

        Assert.That(answer, Is.InstanceOf<Spotted>().With.Property(nameof(Spotted.Care)).EqualTo(care));
    }
}
