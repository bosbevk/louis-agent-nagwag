using System.Globalization;
using System.Text.Json;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Losing;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging;

/// <summary>
/// A photo is kept as it comes in, then the person finder looks at it, and then it goes to the reader. A finder that is
/// broken or slow costs neither.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class JudgedKeepingTests : IPhotoKeeper
{
    private readonly List<(int Found, int Read)> _before = [];
    private readonly List<PhotoScene> _scenes = [];
    private JudgeRig _rig = null!;

    /// <inheritdoc />
    Task<LossCause?> IPhotoKeeper.KeepAsync(PhotoEvent during, EyePhoto photo)
    {
        _before.Add((_rig.Finder.Asked.Count, _rig.Follow.Reader.Asks.Count));
        return Task.FromResult<LossCause?>(null);
    }

    /// <inheritdoc />
    void IPhotoKeeper.NoteLost(PhotoEvent during, IReadOnlyList<PhotoLoss> losses)
    {
    }

    /// <inheritdoc />
    void IPhotoKeeper.NoteRead(WatchPhotoRead read)
    {
    }

    /// <inheritdoc />
    void IPhotoKeeper.KeepScene(PhotoScene scene) => _scenes.Add(scene);

    /// <summary>
    /// What the finder found goes with the photo's record, in the words a kept event is told in. Nobody found is there
    /// too, and a finder that couldn't look says nothing.
    /// </summary>
    [TestCase(true, false, "person 0.87")]
    [TestCase(false, false, "")]
    [TestCase(true, true, null)]
    public async Task WhatTheFinderFound_IsKeptWithThePhoto(bool finds, bool isBroken, string? expected)
    {
        await using var rig = _rig = new JudgeRig(null, finds ? [JudgeRig.Person] : []);
        rig.Finder.Failure = isBroken ? new IOException() : null;
        rig.Follow.Show(FollowRig.AMan());

        await rig.Follow.LookAsync();

        var found = rig.Records.Single(read => read.Verdict is not null).Found;
        Assert.That(found is null ? null : string.Join(", ", found.Boxes.Select(one =>
            string.Create(CultureInfo.InvariantCulture, $"{one.Kind} {one.Sure}"))), Is.EqualTo(expected));
    }

    /// <summary>
    /// "1 person, maybe 2" in the chat is one sure and one maybe in the scene the Manager gets and in the file that is
    /// kept, each in the box the finder drew.
    /// </summary>
    [Test]
    public async Task OneSureAndOneMaybe_AreTheSameInTheChatTheSceneAndTheFile()
    {
        var second = JudgeRig.Person with { Area = new ViewArea(0.7, 0.3, 0.2, 0.6), Score = 0.6 };
        await using var rig = _rig = new JudgeRig(null, JudgeRig.Person, second);
        rig.Follow.Rig.Passed.Keeper = this;
        rig.Follow.Show(FollowRig.AMan());

        await rig.Follow.LookAsync();

        var kept = JsonDocument.Parse(_scenes.Single().Json).RootElement;
        var people = kept.GetProperty("people").EnumerateArray().Select(one => string.Join(' ',
            one.GetProperty("certainty").GetString(),
            one.GetProperty("fields").GetProperty("place").GetProperty("is").GetString()));
        Assert.That(people, Is.EqualTo(new[] { "sure left", "maybe right" }));
        Assert.That(kept.GetProperty("head").GetString(), Does.EndWith("1 person, maybe 1 more."));
        Assert.That(rig.Follow.Rig.Calls.Single().Looked, Does.Contain("1 person, maybe 1 more."));
        Assert.That(string.Join(' ', rig.Follow.Rig.Told.Select(news => news.Steps)), Does.Contain("maybe"));
    }

    /// <summary>
    /// The person's picture has a dog where the finder drew its box. What a model gets has only the third that the
    /// Looking agent named, so there the place stays a guess.
    /// </summary>
    [Test]
    public async Task ADog_IsWhereTheFinderHasIt_InThePersonsPictureAlone()
    {
        var dog = new SpottedBox(SpottedKind.Animal, new ViewArea(0.5, 0.5, 0.2, 0.2), 0.9) { Animal = AnimalKind.Dog };
        await using var rig = _rig = new JudgeRig(null, dog);
        rig.Follow.Rig.Passed.Keeper = this;
        rig.Follow.Show("""
            {"people":0,"writing_to_you":false,"persons":[],"others":[{"kind":"dog","name":"brown dog",
             "match":"another_one","like":null,"spot":"middle","box":null,"does":"walks","colour":"brown",
             "size":"medium"}],"changed":"","cannot_see":""}
            """);

        await rig.LookToTheEndAsync();

        var scene = _scenes.Single();
        // The head is at the left edge of the box, half way along the 230 the blank picture is wide.
        Assert.That(scene.ForPerson, Does.Contain(">dog<").And.Contain("cx=\"120.2\""));
        Assert.That(scene.Text, Does.Contain("seems middle"));
        Assert.That(scene.ForModel, Does.Contain("place is a guess"));
    }

    /// <summary>The knife is in the warning alone, also beside somebody who may be there.</summary>
    [TestCase(false, "Somebody in a black hoodie is sitting on the left.")]
    [TestCase(true, "I see 1 person, maybe 2. One is sitting on the left.")]
    public async Task AKnife_IsToldOnce(bool hasMaybe, string told)
    {
        var second = JudgeRig.Person with { Area = new ViewArea(0.7, 0.3, 0.2, 0.6), Score = 0.6 };
        await using var rig = _rig = new JudgeRig(null, hasMaybe ? [JudgeRig.Person, second] : [JudgeRig.Person]);
        rig.Follow.Show(FollowRig.AMan(does: "", holds: "knife"));

        await rig.LookUntilToldAsync(2);

        Assert.That(rig.Follow.Steps.Take(2),
            Is.EqualTo(new[] { told, "They have what looks like a weapon or a break-in tool: a knife." }));
    }

    /// <summary>The scene counts many people and a few as the chat does.</summary>
    [TestCase(8, 8, "I see about 8 people.", "about 8 people")]
    [TestCase(8, 1, "I see about 8 people.", "about 8 people")]
    [TestCase(3, 1, "1 person, maybe 3", "1 person, maybe 2 more.")]
    public async Task ACrowd_IsCountedTheSame(int found, int counted, string told, string head)
    {
        var boxes = Enumerable.Range(0, found)
            .Select(place => JudgeRig.Person with { Area = new ViewArea(0.02 + (0.12 * place), 0.3, 0.1, 0.6) });
        await using var rig = _rig = new JudgeRig(null, [.. boxes]);
        rig.Follow.Rig.Passed.Keeper = this;
        rig.Follow.Show(FollowRig.AMan());
        rig.Follow.ShowCount(counted);

        await rig.LookToTheEndAsync();

        Assert.That(rig.Follow.Steps[0], Does.Contain(told));
        Assert.That(_scenes.Single().Text, Does.Contain(head));
    }

    /// <summary>A photo asked for by itself is on the disk before the finder or the reader is asked about it.</summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task ASinglePhoto_IsKept_BeforeTheFinderLooks(bool isBroken)
    {
        await using var rig = _rig = new JudgeRig(null, JudgeRig.Person);
        rig.Finder.Failure = isBroken ? new IOException() : null;
        rig.Follow.Rig.Passed.Keeper = this;

        await rig.Follow.LookAsync();

        Assert.That(_before, Is.EqualTo(new[] { (0, 0) }));
        Assert.That(rig.Follow.Reader.Asks, Has.Count.EqualTo(2), "who is there, and all of it");
        // The row looks anew at a photo the finder couldn't look at, which it does when the look came before it.
        Assert.That(rig.Finder.Asked, Has.Count.InRange(1, isBroken ? 2 : 1));
    }

    /// <summary>A finder that never answers holds a photo for its short wait and no longer.</summary>
    [Test]
    public async Task AHangingFinder_LosesNoPhoto()
    {
        await using var rig = _rig = new JudgeRig(null, JudgeRig.Person);
        rig.Finder.TakesToLook = TimeSpan.FromMinutes(5);
        rig.Follow.Rig.Passed.Keeper = this;
        var (clock, waits) = (rig.Follow.Rig.Clock, SpotLimits.Default.LookWaits);

        rig.Follow.Rig.MoveAfterSeconds(3);
        await rig.Follow.Rig.UntilAsync(() => clock.Runs(waits) && rig.Finder.Asked.Count == 1, "The wait");
        clock.Advance(waits);
        await rig.Follow.Rig.UntilAsync(() => rig.Follow.Reader.Asks.Count == 2, "The look without the finder");

        Assert.That(_before, Is.EqualTo(new[] { (0, 0) }));
    }
}
