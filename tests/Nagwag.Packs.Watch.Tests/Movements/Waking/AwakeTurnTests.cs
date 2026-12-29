using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Offering;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Failures;
using Nagwag.Packs.Watch.Photos.Showing.Marked;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking;

/// <summary>
/// What one turn may do, when it may begin, and that nothing in it ends the chat, hides why nobody looked or outlives
/// a wish for quiet.
/// </summary>
public sealed class AwakeTurnTests
{
    /// <summary>A second photo in one turn isn't there to take, whatever the model asks for.</summary>
    [Test]
    public async Task ASecondPhotoInOneTurn_IsRefused()
    {
        await using var rig = new AwakeRig();
        object? second = "never asked";
        rig.Model = async (_, stop) =>
        {
            await rig.SayAsync("A man sits at the desk.");
            second = rig.Turn.TakePhoto(stop);
        };
        rig.Move();
        await rig.UntilWokenAsync(1);

        Assert.That(second, Is.Null);
    }

    /// <summary>What it says is there is taken only once it saw a picture. That it can't tell always is.</summary>
    [Test]
    public async Task WithoutALook_OnlyThatItCannotTell_IsAnEnd()
    {
        await using var rig = new AwakeRig();
        List<bool> taken = [];
        rig.Model = (_, stop) =>
        {
            taken.Add(rig.Turn.TryConclude(Finding.SomethingNew, "A man sits at the desk.", stop));
            taken.Add(rig.Turn.TryConclude(Finding.NothingNew, "", stop));
            taken.Add(rig.Turn.TryConclude(Finding.CannotTell, "Something moved, and I couldn't look.", stop));
            return Task.CompletedTask;
        };
        rig.Move();
        await rig.UntilToldAsync(1);

        Assert.That(taken, Is.EqualTo((bool[])[false, false, true]));
    }

    /// <summary>While the person is busy no turn begins, and what moves meanwhile joins it.</summary>
    [Test]
    public async Task WhileThePersonIsBusy_NothingBegins_AndMovementsJoin()
    {
        await using var rig = new AwakeRig();
        var asked = new TaskCompletionSource();
        var free = new TaskCompletionSource<bool>();
        rig.Person = _ =>
        {
            asked.TrySetResult();
            return free.Task;
        };
        var first = rig.Move();
        await asked.Task;
        rig.Clock.Advance(TimeSpan.FromSeconds(20));
        var second = rig.Move();
        var before = rig.Calls.Count;
        free.SetResult(true);
        await rig.UntilWokenAsync(1);

        Assert.That((before, string.Join(",", rig.Calls[0].Moved.Select(moved => moved.At))),
            Is.EqualTo((0, $"{first},{second}")));
    }

    /// <summary>A person who stays busy hears that nobody looked, and no model is asked.</summary>
    [Test]
    public async Task APersonWhoStaysBusy_HearsThatNobodyLooked()
    {
        await using var rig = new AwakeRig();
        rig.Person = _ => Task.FromResult(false);
        rig.Move();
        await rig.UntilToldAsync(1);

        Assert.That((rig.Calls.Count, rig.Told[0].Why), Is.EqualTo((0, (NoLook?)NoLook.PersonBusy)));
    }

    /// <summary>A model that breaks costs its turn alone: that is told, and the next visit is looked at.</summary>
    [Test]
    public async Task AModelThatFails_IsTold_AndTheNextTurnComes()
    {
        await using var rig = new AwakeRig();
        rig.Model = (_, _) => throw new InvalidOperationException("words nobody may see");
        rig.Move();
        await rig.UntilToldAsync(1);
        rig.Model = (_, _) => rig.SayAsync("A man sits at the desk.");
        rig.MoveAfter(minutes: 2);
        // The line comes just before the look has ended, so the rest after it may begin at the new time.
        await rig.UntilAsync(() =>
        {
            if (rig.Told.Count >= 3) return true;
            rig.Clock.Advance(TimeSpan.FromMilliseconds(100));
            return false;
        }, "The next turn's line");

        Assert.Multiple(() =>
        {
            Assert.That(rig.Told.Select(news => news.Why),
                Is.EqualTo(new NoLook?[] { NoLook.AiFailed, NoLook.SeesAgain, null }));
            Assert.That(string.Join('\n', rig.Log.Lines), Does.Not.Contain("nobody may see"));
            Assert.That(rig.Calls[1].LastFailed, Is.True);
        });
    }

    /// <summary>A model that hangs and hears no stop is left behind once the turn's time is over.</summary>
    [Test]
    public async Task AModelThatHangs_IsLeftBehind()
    {
        await using var rig = new AwakeRig();
        rig.Model = (_, _) => new TaskCompletionSource().Task;
        rig.Move();
        await rig.UntilAsync(() => rig.Calls.Count == 1 && rig.Clock.CountSet(rig.Limits.TurnTime) > 0, "The turn");
        rig.Clock.Advance(rig.Limits.TurnTime);
        await rig.UntilToldAsync(1);

        Assert.That(rig.Told[0].Why, Is.EqualTo(NoLook.AiFailed));
    }

    /// <summary>A photo that didn't come is told with the program's own reason, whatever the model says.</summary>
    [Test]
    public async Task ANoPhoto_IsToldByCode_AndNotInTheModelsWords()
    {
        await using var rig = new AwakeRig();
        rig.Model = (_, stop) =>
        {
            rig.Turn.NoteTrouble(NoLook.Refused, "The camera is too warm.", stop);
            Assert.That(rig.Turn.TryConclude(Finding.NothingNew, "", stop), Is.False, "nothing was seen");
            Assert.That(rig.Turn.TryConclude(Finding.CannotTell, "All is well.", stop), Is.True);
            return Task.CompletedTask;
        };
        var at = rig.Move();
        await rig.UntilToldAsync(1);

        Assert.That(rig.Told.Single(),
            Is.EqualTo(new AwakeNews(at, Said: null, NoLook.Refused, "The camera is too warm.")));
    }

    /// <summary>A camera that stayed busy is told as busy, never as an Eye that is away.</summary>
    [Test]
    public void ACameraThatStaysBusy_IsToldAsBusy([Values] bool wasAsked)
    {
        var busy = new PhotoFailedException(PhotoFailure.CameraBusy);
        Assert.That(Troubles.NoLookFor(busy, wasAsked), Is.EqualTo(NoLook.CameraBusy));
    }

    /// <summary>
    /// An Eye that can't say how it is when something moves is found before anything is paid for: no model is asked,
    /// the person hears why once, and the log has it each time.
    /// </summary>
    [Test]
    public async Task AnEyeThatCantBeRead_WakesNoModel()
    {
        await using var rig = new AwakeRig();
        rig.Health = HealthRead.Unread(new TimeoutException());
        rig.MoveWithNoNewEvent();
        await rig.UntilAsync(() => rig.Log.Lines.Count == 1, "The first refusal");
        rig.Clock.Advance(TimeSpan.FromMinutes(2));
        rig.MoveWithNoNewEvent();
        await rig.UntilAsync(() => rig.Log.Lines.Count == 2, "The second refusal");

        Assert.That((rig.Calls.Count, string.Join(",", rig.Told.Select(news => news.Why))),
            Is.EqualTo((0, $"{NoLook.EyeAway}")));
        Assert.That(rig.Log.Lines.Select(line => line.Text), Is.All.Contains("eye_away"));
    }

    /// <summary>
    /// In quiet nobody is woken, and a turn that runs then is broken off: it ends without its model, which gets no
    /// photo any more and tells nothing.
    /// </summary>
    [Test]
    public async Task Quiet_StopsNewTurns_AndBreaksOffTheOneThatRuns()
    {
        await using var rig = new AwakeRig();
        var goOn = new TaskCompletionSource();
        bool? gotPhotoInQuiet = null;
        rig.Model = async (_, stop) =>
        {
            // It takes no notice of the stop, as a model may.
            await goOn.Task;
            if (rig.Calls.Count > 1) await rig.SayAsync("A man sits at the desk.");
            else gotPhotoInQuiet = rig.Turn.TakePhoto(stop) is not null;
        };
        rig.Move();
        await rig.UntilAsync(() => rig.Calls.Count == 1, "The turn");
        rig.Watch.SetQuiet(true);
        await rig.UntilWokenAsync(1);
        goOn.SetResult();
        await rig.UntilAsync(() => gotPhotoInQuiet is not null, "The model that was left behind");
        rig.MoveAfter(minutes: 2);
        rig.MoveAfter(minutes: 5);
        rig.Watch.SetQuiet(false);
        var after = rig.MoveAfter(minutes: 5);
        await rig.UntilToldAsync(1);

        Assert.That((rig.Calls.Count, gotPhotoInQuiet, rig.Told.Single().MovementAt),
            Is.EqualTo((2, (bool?)false, after)));
    }

    /// <summary>The chat's end ends a turn whose model hangs, within the time the listening has for it.</summary>
    [Test]
    public async Task TheEnd_WaitsForNoModel()
    {
        var rig = new AwakeRig();
        rig.Model = (_, _) => new TaskCompletionSource().Task;
        rig.Move();
        await rig.UntilAsync(() => rig.Calls.Count == 1, "The turn");

        await rig.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));

        Assert.That(rig.Told, Is.Empty);
    }

    /// <summary>What the model says is cut to its bound and cleaned, so it can't work the screen.</summary>
    [Test]
    public async Task WhatItSays_IsCleanedAndCut()
    {
        await using var rig = new AwakeRig();
        rig.Model = (_, _) => rig.SayAsync($"A \u001b[2Jman{new string('n', 400)}");
        rig.Move();
        await rig.UntilToldAsync(1);

        // By its letters, since a comparison by culture finds this one in every text.
        Assert.That(rig.Told[0].Said!.Contains('\u001b'), Is.False);
        Assert.That(rig.Told[0].Said, Has.Length.LessThanOrEqualTo(rig.Limits.AnswerLetters + 20), "and its mark");
    }

    /// <summary>
    /// The photo it told of is offered and opens on nobody's screen by itself. Asked for, exactly that one opens, hours
    /// later too.
    /// </summary>
    [Test]
    public async Task ItsPhoto_OpensOnlyWhenThePersonAsks()
    {
        await using var rig = new AwakeRig();
        rig.Move();
        await rig.UntilToldAsync(1);
        rig.Clock.Advance(TimeSpan.FromHours(8));
        var opened = rig.Screen.Handed.Count;
        var shown = (await rig.Offered.TryShowLastAsync(CancellationToken.None)).How;

        Assert.That((rig.Told[0].HasPhoto, opened, shown, rig.Screen.Handed.Single()),
            Is.EqualTo((true, 0, ShownPhoto.Shown, EventPhotosRig.APhoto)));
    }

    /// <summary>With no screen for photos the AI still says what it is, and offers nothing.</summary>
    [Test]
    public async Task WithNoScreen_ItIsToldWithoutAnOffer()
    {
        await using var rig = new AwakeRig();
        rig.Screen.Reason = "No photo opens here.";
        rig.Move();
        await rig.UntilToldAsync(1);

        Assert.That((rig.Told[0].Said, rig.Told[0].HasPhoto, rig.Offered.Last),
            Is.EqualTo(("A man sits at the desk.", false, (EyePhoto?)null)));
    }

    /// <summary>The oldest photo goes first, by number and by size, and the newest is always the last.</summary>
    [TestCase(2, 1000, 2)]
    [TestCase(50, 25, 2)]
    [TestCase(50, 9, 0)]
    public void OfferedPhotos_AreBounded(int number, int bytes, int kept)
    {
        var limits = WakeLimits.Default with { PhotosKept = number, PhotoBytes = bytes };
        var offered = new OfferedPhotos(limits, new KeptScreen());
        EyePhoto[] photos = [.. Enumerable.Range(1, 3).Select(id => new EyePhoto(new byte[10], $"Photo {id}."))];
        foreach (var photo in photos) offered.TryKeep(new OfferedPhoto(photo));

        Assert.That((offered.Count, offered.Last), Is.EqualTo((kept, kept == 0 ? null : photos[2])));
    }
}
