using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Service.Kept;
using static Nagwag.Devices.Service.Tests.Kept.KeptScene;

namespace Nagwag.Devices.Service.Tests.Kept;

/// <summary>
/// One camera, one drawer of strips and several readers at the same queue at once: every reader hears of every number
/// exactly once, as a photo with its strip or as a counted gap.
/// </summary>
public class KeptRacesTests
{
    private const int Photos = 5000;
    private const int Readers = 4;
    private static readonly TimeSpan Longest = TimeSpan.FromSeconds(60);

    /// <summary>
    /// The room is so small that the oldest go all the while, and still nothing is stepped over, told twice or given
    /// without its strip.
    /// </summary>
    [Test]
    public async Task EveryReader_HearsOfEveryNumberOnce()
    {
        using var scene = new KeptScene(KeptLimits.Default with { MaxBytes = 1000 });
        using var tooLong = new CancellationTokenSource(Longest);
        var token = tooLong.Token;

        // The camera stops half way until each reader has had a photo, so all of them really meet.
        using var stillToMeet = new CountdownEvent(Readers);
        var readers = Enumerable.Range(0, Readers)
            .Select(_ => Task.Run(() => ReadAll(scene, stillToMeet, token), token)).ToList();
        var drawer = Task.Run(() => DrawUntilRead(scene, readers, token), token);
        var camera = Task.Run(() => TakeAll(scene, stillToMeet, token), token);

        await camera;
        var heard = await Task.WhenAll(readers);
        await drawer;

        Assert.Multiple(() =>
        {
            foreach (var reader in heard)
            {
                Assert.That(reader.Mistake, Is.Null);
                Assert.That(reader.Given + reader.Lost, Is.EqualTo(Photos));
            }
        });
    }

    /// <summary>The camera: photos as fast as they come, every seventh one never taken.</summary>
    private static void TakeAll(KeptScene scene, CountdownEvent stillToMeet, CancellationToken token)
    {
        for (var count = 1; count <= Photos; count++)
        {
            token.ThrowIfCancellationRequested();
            if (count == Photos / 2) stillToMeet.Wait(token);
            if (count % 7 == 0) scene.Pictures.NoteMissing(GapReason.CameraFailed);
            else scene.AddUndrawn();

            if (count % 5 == 0) Thread.Yield();
        }
    }

    /// <summary>The drawer: one strip after another, every eleventh one failing, until all readers are done.</summary>
    private static void DrawUntilRead(KeptScene scene, List<Task<Heard>> readers, CancellationToken token)
    {
        while (!readers.TrueForAll(reader => reader.IsCompleted))
        {
            token.ThrowIfCancellationRequested();
            if (!scene.Pictures.TryTakeForStrip(out var number, out var frame)) Thread.Yield();
            else if (number.Place % 11 == 0) scene.Pictures.NoteStripFailed(number);
            else scene.Pictures.FinishStrip(number, WithStrip(frame));
        }
    }

    /// <summary>One reader: asks on after the last number it heard of, until it has heard of all.</summary>
    private static Heard ReadAll(KeptScene scene, CountdownEvent stillToMeet, CancellationToken token)
    {
        KeptNumber? upTo = null;
        long given = 0, lost = 0;
        while ((upTo?.Place ?? 0) < Photos)
        {
            token.ThrowIfCancellationRequested();
            var group = scene.Pictures.ReadAfter(upTo, 4);
            if (FindMistake(group, upTo?.Place ?? 0) is { } mistake) return new Heard(given, lost, mistake);

            if (given == 0 && group.Pictures.Count > 0) stillToMeet.Signal();
            given += group.Pictures.Count;
            lost += group.Gaps.Sum(gap => gap.CountMissing());
            upTo = group.ReadUpTo;
        }

        return new Heard(given, lost, null);
    }

    /// <summary>What is wrong with one read, if anything: a number twice, one left out, or a missing strip.</summary>
    private static string? FindMistake(KeptGroup group, long after)
    {
        var missing = GapsIn(group).SelectMany(gap => Places(gap.First, gap.Last));
        var told = PlacesIn(group).Concat(missing).Order().ToList();
        var due = Places(after + 1, group.ReadUpTo?.Place ?? 0).ToList();
        if (!told.SequenceEqual(due)) return $"after {after}: {string.Join(',', told)}";

        return group.Pictures.Any(picture => !picture.Picture.HasStrip) ? $"after {after}: no strip" : null;
    }

    /// <summary>Every place from one to another, both included.</summary>
    private static IEnumerable<long> Places(long first, long last)
    {
        for (var place = first; place <= last; place++) yield return place;
    }

    /// <summary>What one reader heard: how many photos, how many missing ones, and the first mistake if any.</summary>
    private sealed record Heard(long Given, long Lost, string? Mistake);
}
