using LouisAgent.Abstractions.Guardrails.Frames;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Offering;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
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

    private const string OpenAlready =
        "You opened that photo for this message already, so it wasn't opened again. It is the photo of what you told " +
        "them:";

    private readonly KeptScreen _screen = new();
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 24, 19, 0, 0, TimeSpan.Zero));
    private readonly WatchNotes _notes;
    private readonly OfferedPhotos _photos;
    private readonly ToldPhotoTools _tools;
    private readonly EyePhoto _first = new(new byte[10], "The first.");
    private readonly EyePhoto _second = new(new byte[10], "The second.");

    /// <summary>A chat whose waking has begun, with room for two photos.</summary>
    public ToldPhotoToolsTests()
    {
        _photos = new OfferedPhotos(WakeLimits.Default with { PhotosKept = 2 }, _screen);
        _notes = new WatchNotes(_clock) { Photos = _photos };
        _tools = new ToldPhotoTools(_notes, () => Message);
    }

    /// <summary>Which message of the person's is being answered.</summary>
    private string? Message { get; set; } = "a chat/1";

    /// <summary>Each is handed over once, the oldest first, the newest twenty, and older ones are counted.</summary>
    [Test]
    public void WhatWasTold_IsHandedOverOnce_AtMostTwenty()
    {
        for (var told = 1; told <= 23; told++) _notes.Add(new NewsOrigin(Both), At("18:00"), $"Told {told}.");

        var first = _notes.TakeNew();
        var again = _notes.TakeNew();
        _notes.Add(new NewsOrigin(NoticingSensors.Radar), At("18:20"), "Told more.");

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

    /// <summary>
    /// The same time on two nights is two different ones: the one of another day carries its date, in the list and in
    /// the answer, and what is handed over only then has it too.
    /// </summary>
    [Test]
    public async Task ANoteOfAnotherDay_HasItsDate()
    {
        Tell("18:17", "Woman 2 walks to the gate.", new OfferedPhoto(_first));
        _clock.Advance(TimeSpan.FromDays(1));
        Tell("18:17", "I see man 1.", new OfferedPhoto(_second));

        var wrong = await Show(7);
        var answer = await Show(1);

        Assert.Multiple(() =>
        {
            Assert.That(wrong, Does.EndWith("1 (24 December 18:17), 2 (18:17)"));
            Assert.That(answer, Does.Contain("24 December 18:17  Woman 2 walks to the gate."));
            Assert.That(_notes.TakeNew().Notes.Select(note => note.At),
                Is.EqualTo(new[] { "24 December 18:17", "18:17" }));
        });
    }

    /// <summary>
    /// A model that asks twice for one number in one message opens one window, and hears that it is open. Another
    /// number, and the same one for the next message, opens again.
    /// </summary>
    [Test]
    public async Task OneMessage_OpensEachPhotoOnce()
    {
        Tell("18:17", "Woman 2 walks to the gate.", new OfferedPhoto(_first));
        Tell("18:20", "I see man 1.", new OfferedPhoto(_second));

        await Task.WhenAll(Show(1), Show(1));
        var again = await Show(1);
        await Show(2);
        Message = "a chat/2";
        await Show(1);

        Assert.That(again, Is.EqualTo($"{OpenAlready}\n{Framed("18:17  Woman 2 walks to the gate.")}"));
        Assert.That(_screen.Handed, Is.EqualTo(new[] { _first, _second, _first }));
    }

    /// <summary>One that didn't open is not open, so the same message may ask for it again.</summary>
    [Test]
    public async Task APhotoThatDidNotOpen_MayBeAskedForAgain()
    {
        _screen.Shows = _ => Task.FromResult<string?>("It broke.");
        Tell("18:17", "I see man 1.", new OfferedPhoto(_first));
        await Show(1);
        _screen.Shows = _ => Task.FromResult<string?>(null);

        Assert.That(await Show(1), Does.StartWith(Handed));
    }

    /// <summary>When the person read only a part, the answer has all that was seen, so the rest can be told.</summary>
    [Test]
    public async Task WhatThePersonDidNotRead_IsInTheAnswerToo()
    {
        var photo = new OfferedPhoto(_first);
        Assert.That(_photos.TryKeep(photo), Is.True);
        _notes.Add(new NewsOrigin(Both, photo.Id), At("18:17"), "I see man 1. I saw more than this. Ask me.",
            "I see man 1. Woman 2 waves.");

        Assert.That(await Show(1), Is.EqualTo($"{Handed}\n" + Framed(
            "18:17  I see man 1. I saw more than this. Ask me.\nThey read only that. All that you saw:\n" +
            "I see man 1. Woman 2 waves.")));
    }

    /// <summary>Keeps this photo and adds what was told of it, as the waking does.</summary>
    private void Tell(string at, string sentence, OfferedPhoto photo)
    {
        Assert.That(_photos.TryKeep(photo), Is.True);
        _notes.Add(new NewsOrigin(Both, photo.Id), At(at), sentence);
    }

    /// <summary>This time of the day it is now.</summary>
    private DateTimeOffset At(string time) =>
        new(DateOnly.FromDateTime(_clock.GetUtcNow().DateTime), TimeOnly.ParseExact(time, "HH:mm", null),
            TimeSpan.Zero);

    /// <summary>The AI calls the tool with this number.</summary>
    private Task<string> Show(int number) => _tools.ShowToldPhoto(number, CancellationToken.None);

    /// <summary>These words as the frame for outside words shows them.</summary>
    private static string Framed(string within) =>
        new OutsideText(new OutsideSource(OutsideSourceKind.ToolResult, "ShowToldPhoto"), within).Framed();
}
