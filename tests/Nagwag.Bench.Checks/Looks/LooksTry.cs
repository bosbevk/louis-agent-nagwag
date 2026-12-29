using System.Diagnostics;
using System.Globalization;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using LouisAgent.Core.Usage.Records;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Evals.Stops;
using Nagwag.Bench.Checks.Messages.Holes.Looks;
using Nagwag.Bench.Checks.Messages.Looks;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Marks.Telling;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.First;
using Nagwag.Packs.Watch.Reading.People.Postures;
using Nagwag.Pictures.Cutting;
using Nagwag.Pictures.Marking;
using Nagwag.Pictures.Opening;

namespace Nagwag.Bench.Checks.Looks;

/// <summary>
/// Has the reader look at each photo twice, quickly at a small copy and then in full, and draws the boxes of each look
/// on a copy of its own, so a person can lay them side by side. It judges nothing: which boxes are better is for their
/// eyes.
/// </summary>
/// <param name="reader">The model that reads.</param>
/// <param name="limits">What a reading is held to, with how the model gives places.</param>
/// <param name="screen">Where the person reads how it goes.</param>
public sealed class LooksTry(LiveReader reader, ReadingLimits limits, TextWriter screen)
{
    /// <summary>The most a run may spend, in US dollars.</summary>
    public const decimal MostUsd = 0.05m;

    private readonly HeardModel _model = new(reader.Model);

    /// <summary>How little thinking the model was found to take for the quick look.</summary>
    private ReasoningEffort _effort = ReasoningEffort.None;

    /// <summary>Looks at them all, and says whether it came to the end. Nothing is asked after this stop.</summary>
    public async Task<EvalVerdict> RunAsync(AskedPhotos asked, CancellationToken stopping = default)
    {
        Directory.CreateDirectory(asked.MarkedFolder);
        using var spent = UsageScope.Begin(host: EvalsSettings.Name);
        var limit = new SpendingLimit(spent, MostUsd);
        using var held = UsageScope.Begin(session: nameof(LooksTry), check: limit);
        var starts = new LooksStartHoles(reader.Name, asked.Files.Count, limit.Describe(reader.ShownIn));
        await screen.WriteLineAsync(MessageText.Format(LooksUserText.Starts, starts));

        var pictures = new PictureReader(_model, limits, TimeProvider.System);
        try
        {
            foreach (var file in asked.Files) await LookTwiceAsync(pictures, file, asked.MarkedFolder, stopping);
        }
        // Whatever broke the model once would break it for the next photo too.
        catch (Exception broken)
        {
            await screen.WriteLineAsync(StopReason.Of(broken, reader.Name, reader.ShownIn, limit, stopping));
            return EvalVerdict.Unfinished;
        }

        var ends = new PhotoFolderHoles(asked.MarkedFolder);
        await screen.WriteLineAsync(MessageText.Format(LooksUserText.Ends, ends));
        return EvalVerdict.Passed;
    }

    /// <summary>Both looks at one photo, each with its own marked copy.</summary>
    private async Task LookTwiceAsync(PictureReader pictures, string file, string folder, CancellationToken stopping)
    {
        var picture = new PictureToRead(await File.ReadAllBytesAsync(file, stopping), Strip: null);
        await LookAsync(LookKind.Quick, async () => (await ReadFirstAsync(pictures, picture, stopping)).Boxes);
        await LookAsync(LookKind.Full, async () =>
        {
            var look = await pictures.ReadLookAsync(picture, listed: [], stopping);
            return look.Marks is { } marks
                ? LabelledMarks.Of(marks, [.. look.Persons.Select(person => person.Word.Wire())],
                    [
                        .. look.Persons.Select(person =>
                            new PlateWords(person.Looks.TellClothing(), person.Posture.TellOnPhoto()))
                    ])
                : null;
        });

        async Task LookAsync(LookKind kind, Func<Task<LabelledMarks?>> read)
        {
            var name = Path.GetFileNameWithoutExtension(file);
            var began = Stopwatch.GetTimestamp();
            try
            {
                var marks = await read();
                var seconds = SecondsSince(began);
                var copy = Path.Combine(folder, $"{name}.{kind.Wire()}.jpg");
                await File.WriteAllBytesAsync(copy, Draw(picture.Jpeg.ToArray(), marks), stopping);
                var looked = new LookedHoles(name, kind.Wire(), marks?.All.Count ?? 0, seconds,
                    _model.Tokens?.InputTokenCount, _model.Tokens?.OutputTokenCount);
                await screen.WriteLineAsync(MessageText.Format(LooksUserText.Looked, looked));
            }
            // One answer that is no reading, or came too late, says nothing of the next.
            catch (ReadingFailedException failed) when (_model.Broken is null)
            {
                var why = failed.Fault is { } fault ? fault.Wire() : $"{failed.Why}";
                var none = new NotReadHoles(name, kind.Wire(), SecondsSince(began), why);
                await screen.WriteLineAsync(MessageText.Format(LooksUserText.NotRead, none));
            }
            catch (ReadingFailedException) when (_model.Broken is { } broken)
            {
                throw broken;
            }
        }
    }

    /// <summary>The quick look, with the least thinking the model takes, as the chat asks for it.</summary>
    private async Task<FirstSight> ReadFirstAsync(PictureReader pictures,
        PictureToRead picture, CancellationToken stopping)
    {
        try
        {
            return await pictures.ReadFirstAsync(picture, _effort, stopping);
        }
        catch (ReadingFailedException failed)
            when (failed.Why is ReadingFailure.BadRequest && _effort == ReasoningEffort.None)
        {
            _effort = ReasoningEffort.Low;
            return await pictures.ReadFirstAsync(picture, _effort, stopping);
        }
    }

    /// <summary>The seconds since this moment, as a person reads them on any machine.</summary>
    private static string SecondsSince(long began) =>
        string.Create(CultureInfo.InvariantCulture, $"{Stopwatch.GetElapsedTime(began).TotalSeconds:0.0}");

    /// <summary>A copy of the photo with these boxes on it, by the pen the chat draws with.</summary>
    private static byte[] Draw(byte[] jpeg, LabelledMarks? marks)
    {
        var size = PictureSize.TryRead(jpeg) ?? throw new PictureRefusedException(PictureFault.Unreadable);
        LabelledBox[] boxes =
        [
            .. (marks?.All ?? []).Select(mark =>
                mark.DrawnAt(PictureBox.Of(mark.Mark.Area, size, stripHeight: 0)))
        ];
        return PictureMarker.Mark(jpeg, stripHeight: 0, boxes, note: "");
    }
}
