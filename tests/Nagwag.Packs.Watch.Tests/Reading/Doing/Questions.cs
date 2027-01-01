using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Doing.Asking;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;

namespace Nagwag.Packs.Watch.Tests.Reading.Doing;

/// <summary>Questions about what is done, and the reader that asks them of a pretend model.</summary>
internal static class Questions
{
    /// <summary>The limits these tests ask within.</summary>
    public static readonly DoingLimits Room = new(
        AnswerTokens: 300, LongestAnswer: TimeSpan.FromSeconds(15), Steps: 3, WhatLetters: 40, NowLetters: 80);

    /// <summary>
    /// A question about photos 1 to <paramref name="photos"/>, the second of them whole. The collage, or each small
    /// picture, has its own number inside, and the newest photo beside a collage has 9.
    /// </summary>
    public static DoingQuestion About(int photos, DoingWay way = DoingWay.Collage)
    {
        DoingPhoto[] small =
        [
            .. Enumerable.Range(1, photos)
                .Select(number => new DoingPhoto(number, $"14:00:0{number}", IsWhole: number == 2))
        ];
        return way switch
        {
            DoingWay.Collage =>
                new DoingQuestion(way, small, ReadingTry.Jpegs(1), new PictureToRead(ReadingTry.Jpeg(9), null)),
            DoingWay.FilmStrip => new DoingQuestion(way, small, ReadingTry.Jpegs(1), Newest: null),
            _ => new DoingQuestion(way, small, ReadingTry.Jpegs(photos), Newest: null)
        };
    }

    /// <summary>What the model is read to say of six photos.</summary>
    public static Task<DoingReading> ReadAsync(PretendModel model, TimeProvider? clock = null,
        CancellationToken cancellationToken = default) =>
        new PictureReader(model, ReadingLimits.Default, clock ?? TimeProvider.System)
            .ReadDoingAsync(About(6), Room, cancellationToken);
}
