using LouisAgent.Abstractions.Guardrails.Frames;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Offering;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Told;

/// <summary>What the watchman told, and the tool that opens the photo of one of those things.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class ToldPhotoToolsTests
{
    private const NoticingSensors Both = NoticingSensors.MotionSensor | NoticingSensors.Radar;

    private const string Handed =
        "The photo was handed to the person's screen. Whether they have seen it isn't known. It is the photo of what " +
        "you told them:";

    private readonly KeptScreen _screen = new();
    private readonly WatchNotes _notes = new();
    private readonly OfferedPhotos _photos;
    private readonly EyePhoto _first = new(new byte[10], "The first.");
    private readonly EyePhoto _second = new(new byte[10], "The second.");

    /// <summary>A chat whose waking has begun, with room for two photos.</summary>
    public ToldPhotoToolsTests()
    {
        _photos = new OfferedPhotos(WakeLimits.Default with { PhotosKept = 2 }, _screen);
        _notes.Photos = _photos;
    }

    /// <summary>Each is handed over once, the oldest first, the newest twenty, and older ones are counted.</summary>
    [Test]
    public void WhatWasTold_IsHandedOverOnce_AtMostTwenty()
    {
        for (var told = 1; told <= 23; told++) _notes.Add(new NewsOrigin(Both), "18:00", $"Told {told}.");

        var first = _notes.TakeNew();
        var again = _notes.TakeNew();
        _notes.Add(new NewsOrigin(NoticingSensors.Radar), "18:20", "Told more.");

        Assert.Multiple(() =>
        {
            Assert.That(first.Notes.Select(note => note.Number), Is.EqualTo(Enumerable.Range(4, 20)));
            Assert.That((first.LeftOut, again.Notes, again.LeftOut), Is.EqualTo((3, Array.Empty<ToldNote>(), 0)));
            Assert.That(_notes.TakeNew().Notes, Is.EqualTo((ToldNote[])
                [new(24, "18:20", NoticingSensors.Radar, "Told more.", HasPhoto: false)]));
        });
    }

    /// <summary>The photo of the number asked for opens, not the newest, and the answer says what was told.</summary>
    [Test]
    public async Task TheNumbersOwnPhoto_Opens()
    {
        Tell("18:17", "Woman 2 walks to the gate.", new OfferedPhoto(_first));
        Tell("18:20", "I see man 1.", new OfferedPhoto(_second));

        var answer = await Show(1);

        Assert.That(_screen.Handed.Single(), Is.SameAs(_first));
        Assert.That(answer, Is.EqualTo($"{Handed}\n{Framed("18:17  Woman 2 walks to the gate.")}"));
    }

    /// <summary>A photo with somebody and no box says that nobody could be pointed at.</summary>
    [Test]
    public async Task APersonWithNoBox_IsSaid()
    {
        Tell("18:17", "I see somebody.", new OfferedPhoto(_first, new LabelledMarks([]), PeopleSeen.One));

        var answer = await Show(1);

        Assert.That(answer, Is.EqualTo($"{Handed}\n{Framed("18:17  I see somebody.")}\n" +
            "Nobody on it has a box, so say that you couldn't point at them on the photo."));
    }

    /// <summary>A number that isn't there brings the numbers and times there are, and opens nothing.</summary>
    [Test]
    public async Task AWrongNumber_NamesThoseThereAre()
    {
        Tell("18:17", "Woman 2 walks to the gate.", new OfferedPhoto(_first));
        Tell("18:20", "I see man 1.", new OfferedPhoto(_second));

        var answer = await Show(7);

        Assert.That(answer, Is.EqualTo("No photo was opened. You told nothing with the number 7. The numbers there " +
            "are, with their times: 1 (18:17), 2 (18:20)"));
        Assert.That(_screen.Handed, Is.Empty);
    }

    /// <summary>A photo that was let go is said to be gone, and no other opens in its place.</summary>
    [Test]
    public async Task APhotoThatIsGone_IsSaid()
    {
        Tell("18:17", "Woman 2 walks to the gate.", new OfferedPhoto(_first));
        Tell("18:20", "I see man 1.", new OfferedPhoto(_second));
        Tell("18:31", "I see man 3.", new OfferedPhoto(_second with { Said = "The third." }));

        var answer = await Show(1);

        Assert.That(answer, Is.EqualTo("No photo was opened. The photo of number 1 can't be opened. Don't take a new " +
            $"one in its place. What you told:\n{Framed("18:17  Woman 2 walks to the gate.")}\n" +
            "The numbers whose photo can be opened: 2 (18:20), 3 (18:31)"));
        Assert.That(_screen.Handed, Is.Empty);
    }

    /// <summary>With nothing told there is no photo to open.</summary>
    [Test]
    public async Task WithNothingTold_ThereIsNoPhoto() =>
        Assert.That(await Show(1),
            Is.EqualTo("No photo was opened. You told nothing yet in this chat, so there is no photo of it."));

    /// <summary>A screen that fails to open it says so.</summary>
    [Test]
    public async Task APhotoThatWontOpen_IsSaid()
    {
        _screen.Shows = _ => Task.FromResult<string?>("It broke.");
        Tell("18:17", "I see man 1.", new OfferedPhoto(_first));

        Assert.That(await Show(1), Is.EqualTo("No photo was opened. It couldn't be opened on this computer. Don't " +
            $"take a new one in its place. What you told:\n{Framed("18:17  I see man 1.")}"));
    }

    /// <summary>Keeps this photo and adds what was told of it, as the waking does.</summary>
    private void Tell(string at, string sentence, OfferedPhoto photo)
    {
        Assert.That(_photos.TryKeep(photo), Is.True);
        _notes.Add(new NewsOrigin(Both, photo.Id), at, sentence);
    }

    /// <summary>The AI calls the tool with this number.</summary>
    private Task<string> Show(int number) =>
        new ToldPhotoTools(_notes).ShowToldPhoto(number, CancellationToken.None);

    /// <summary>These words as the frame for outside words shows them.</summary>
    private static string Framed(string within) =>
        new OutsideText(new OutsideSource(OutsideSourceKind.ToolResult, "ShowToldPhoto"), within).Framed();
}
