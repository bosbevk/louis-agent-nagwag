using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Presence;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.CloseUps;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Pretend;
using Nagwag.Packs.Watch.Spotting.Verdicts;
using Nagwag.Packs.Watch.Testing.Spotting;
using Nagwag.Packs.Watch.Tests.Movements.Waking;

namespace Nagwag.Packs.Watch.Tests.Spotting.Stills.Fixed;

/// <summary>The watch itself goes by the animals that are part of the view, from one visit to the next.</summary>
public sealed class FixedAnimalInTheWatchTests
{
    /// <summary>
    /// Once a tree stood for a minute a photo with nothing else is clearly empty and has nothing to keep, also in the
    /// next visit. Until then it is an animal.
    /// </summary>
    [Test]
    public async Task APhotoWithOnlyATree_IsClearlyEmpty()
    {
        await using var rig = new AwakeRig();
        var tree = new SpottedBox(SpottedKind.Animal, new ViewArea(0.83, 0.54, 0.05, 0.13), 0.7)
        { Animal = AnimalKind.Giraffe };
        var finder = new PretendSpotter(TimeProvider.System) { Boxes = [tree] };
        var judge = rig.Parts.WithSpotter(new FittedSpotter(finder, SpotLimits.Default), null, rig.Limits).Judge!;
        var nobody = new WatchVerdict(SpotterSaid.None, ModelSaid.Nobody, PersonVerdict.Nobody, 0,
            SecondOpinion.None, 0);
        var photos = new[] { 0, 30, 60, 90 }.Select(Photo).ToList();

        List<VisitSubject> subjects = [];
        foreach (var photo in photos)
        {
            if (photo == photos[^1]) judge.BeginVisit();
            subjects.Add(await judge.ObserveAsync(photo, CancellationToken.None).WaitAsync(SpotterPhotos.Patience));
        }

        Assert.That(subjects, Is.EqualTo(new[]
        {
            VisitSubject.AnimalOnly, VisitSubject.AnimalOnly, VisitSubject.Absent, VisitSubject.Absent
        }));
        Assert.That(photos.Select(photo => judge.IsClearlyEmpty(photo, nobody)),
            Is.EqualTo(new[] { false, false, true, true }));
        Assert.That(judge.ListFound(photos[^1])!.Boxes, Is.Empty, "a mark on the kept photo");
        Assert.That(judge.FindShown(photos[^1].TakenAt!.Value), Is.Null, "a photo to show");

        EyePhoto Photo(int second) => new(new byte[] { 1 }, "")
        {
            CaptureSequence = second + 1,
            AskedAt = TimeProvider.System.GetTimestamp(),
            TakenAt = rig.Clock.GetUtcNow() + TimeSpan.FromSeconds(second)
        };
    }
}
