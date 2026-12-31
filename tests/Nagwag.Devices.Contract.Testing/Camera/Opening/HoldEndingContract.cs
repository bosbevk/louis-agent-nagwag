using Nagwag.Devices.Contract.Camera.HeldBack;
using Nagwag.Devices.Contract.Camera.Open;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Contract.Testing.Camera.Opening;

/// <summary>
/// How every hold on an open camera ends: always, with its program gone and with what ended it, and the camera then
/// rests a while before it is opened again.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public static class HoldEndingContract
{
    /// <summary>Every check of a hold's end, each a case under its own name.</summary>
    public static IEnumerable<TestCaseData> Cases =>
    [
        CameraOpeningContract.Case(LetGo_ItSaysWhy_AndNoPictureComesAfter),
        CameraOpeningContract.Case(LetGoTwice_TheFirstReasonStays),
        CameraOpeningContract.Case(WhenItsOwnerFallsSilent_ItEndsByItself),
        CameraOpeningContract.Case(AsLongAsItsOwnerHoldsOn_ItGoesOn),
        CameraOpeningContract.Case(TooWarm_ItEndsByItsHeat_AndTakesSinglePhotosAgain),
        CameraOpeningContract.Case(WhenItsModuleFails_ItEndsAsLost_AsItsHealthSays),
        CameraOpeningContract.Case(AfterAHold_ItRestsBeforeItIsOpenedAgain),
        CameraOpeningContract.Case(ALateLetGo_NeverEndsALaterHold)
    ];

    /// <summary>
    /// Its owner lets it go. The end says for what, the program is gone by then, and no picture was taken after it.
    /// </summary>
    public static async Task LetGo_ItSaysWhy_AndNoPictureComesAfter(ICameraOpeningRig rig)
    {
        var held = await HeldOpen.OpenAsync(rig);

        var end = await held.LetGoAsync(LetGoWhy.State).WaitAsync(HeldOpen.Patience);
        bool isThere = rig.IsProgramThere;
        rig.Rest(ICameraOpeningRig.Pace * 4);

        Assert.That(end, Is.EqualTo(new OpenCameraEnd(OpenCameraEndedBy.State)));
        Assert.That(await held.Ended.WaitAsync(HeldOpen.Patience), Is.EqualTo(end));
        Assert.That((isThere, held.HoldOn()), Is.EqualTo((false, false)));
        Assert.That(await HeldOpen.ReadToTheEndAsync(held), Has.Exactly(1).Items);
    }

    /// <summary>Letting go of what is let go already does nothing more, and gives the same end.</summary>
    public static async Task LetGoTwice_TheFirstReasonStays(ICameraOpeningRig rig)
    {
        var held = await HeldOpen.OpenAsync(rig);

        var first = await held.LetGoAsync(LetGoWhy.Asked).WaitAsync(HeldOpen.Patience);
        var second = await held.LetGoAsync(LetGoWhy.State).WaitAsync(HeldOpen.Patience);

        Assert.That((first.By, second.By), Is.EqualTo((OpenCameraEndedBy.Asked, OpenCameraEndedBy.Asked)));
    }

    /// <summary>
    /// The owner is stuck, or its letting go never arrived. The camera closes by itself when the time is over, and not
    /// one picture sooner.
    /// </summary>
    public static async Task WhenItsOwnerFallsSilent_ItEndsByItself(ICameraOpeningRig rig)
    {
        var held = await HeldOpen.OpenAsync(rig);
        int pictures = (int)(OpenCameraLimits.LongestWithoutAWord / ICameraOpeningRig.Pace);
        Assert.That(held.HoldOn(), Is.True);

        for (int sent = 1; sent < pictures; sent++) await rig.SendNextAsync();
        bool endedTooSoon = held.Ended.IsCompleted;
        await rig.SendNextAsync();
        var end = await held.Ended.WaitAsync(HeldOpen.Patience);

        Assert.That(endedTooSoon, Is.False);
        Assert.That(end, Is.EqualTo(new OpenCameraEnd(OpenCameraEndedBy.Silence)));
        Assert.That(rig.IsProgramThere, Is.False);
    }

    /// <summary>An owner that says so each time holds it for as long as it likes.</summary>
    public static async Task AsLongAsItsOwnerHoldsOn_ItGoesOn(ICameraOpeningRig rig)
    {
        var held = await HeldOpen.OpenAsync(rig);

        await HeldOpen.RunOnAsync(rig, held, pictures: 60);

        Assert.That((held.Ended.IsCompleted, rig.Openings), Is.EqualTo((false, 1)));
    }

    /// <summary>
    /// Its heat closes it though its owner holds on. That is no failure: once it has rested it takes single photos, and
    /// it isn't opened.
    /// </summary>
    public static async Task TooWarm_ItEndsByItsHeat_AndTakesSinglePhotosAgain(ICameraOpeningRig rig)
    {
        var held = await HeldOpen.OpenAsync(rig);

        rig.WarmUp();
        await rig.SendNextAsync();
        var end = await held.Ended.WaitAsync(HeldOpen.Patience);
        rig.Rest(OpenCameraLimits.RestAfterAHold);
        var photo = await HeldOpen.OutcomeOfAsync(
            rig.Camera.CaptureAsync(PictureRequest.Usual, CancellationToken.None));
        var opening = await HeldOpen.OutcomeOfAsync(rig.Opener.OpenAsync(CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(end, Is.EqualTo(new OpenCameraEnd(OpenCameraEndedBy.Heat, PartReason.Overheated)));
            Assert.That(photo, Is.Null);
            Assert.That(opening, Is.TypeOf<CameraHeldBackException>()
                .With.Property(nameof(CameraHeldBackException.Why)).EqualTo(HeldBackWhy.KeptClosed));
            Assert.That((rig.Openings, rig.IsProgramThere), Is.EqualTo((1, false)));
        });
    }

    /// <summary>The module fails while it is open. The end says so, for the reason its health gives.</summary>
    public static async Task WhenItsModuleFails_ItEndsAsLost_AsItsHealthSays(ICameraOpeningRig rig)
    {
        var held = await HeldOpen.OpenAsync(rig);

        rig.FailModule();
        await rig.SendNextAsync();
        var end = await held.Ended.WaitAsync(HeldOpen.Patience);
        var module = await CameraOpeningContract.ModuleOfAsync(rig);

        Assert.That(module.Condition, Is.EqualTo(PartCondition.Unavailable));
        Assert.That(end, Is.EqualTo(new OpenCameraEnd(OpenCameraEndedBy.Lost, module.Reason)));
        Assert.That(rig.IsProgramThere, Is.False);
    }

    /// <summary>
    /// Asked again at once, it says how long it still rests and starts nothing. When that is over it opens with new
    /// pictures and none of the old.
    /// </summary>
    public static async Task AfterAHold_ItRestsBeforeItIsOpenedAgain(ICameraOpeningRig rig)
    {
        var first = await HeldOpen.OpenAsync(rig);
        await first.LetGoAsync(LetGoWhy.Asked).WaitAsync(HeldOpen.Patience);

        rig.Rest(OpenCameraLimits.RestAfterAHold - TimeSpan.FromMilliseconds(1));
        var tooSoon = await HeldOpen.OutcomeOfAsync(rig.Opener.OpenAsync(CancellationToken.None));
        int meanwhile = rig.Openings;
        rig.Rest(TimeSpan.FromMilliseconds(1));
        var openedAt = rig.Clock.GetUtcNow();
        var second = await HeldOpen.OpenAsync(rig);
        await second.LetGoAsync(LetGoWhy.Asked).WaitAsync(HeldOpen.Patience);

        Assert.That(tooSoon, Is.TypeOf<CameraHeldBackException>()
            .With.Property(nameof(CameraHeldBackException.Left)).EqualTo(TimeSpan.FromMilliseconds(1)));
        Assert.That((meanwhile, rig.Openings), Is.EqualTo((1, 2)));
        Assert.That((await HeldOpen.ReadToTheEndAsync(second)).Select(picture => picture.TakenAtUtc),
            Is.EqualTo(new[] { openedAt + ICameraOpeningRig.Pace }));
    }

    /// <summary>An owner lets an old hold go once more, long after. The one that is there now goes on.</summary>
    public static async Task ALateLetGo_NeverEndsALaterHold(ICameraOpeningRig rig)
    {
        var old = await HeldOpen.OpenAsync(rig);
        await old.LetGoAsync(LetGoWhy.Asked).WaitAsync(HeldOpen.Patience);
        rig.Rest(OpenCameraLimits.RestAfterAHold);
        var held = await HeldOpen.OpenAsync(rig);

        await old.LetGoAsync(LetGoWhy.State).WaitAsync(HeldOpen.Patience);
        await HeldOpen.RunOnAsync(rig, held, pictures: 2);

        Assert.That((held.Ended.IsCompleted, rig.IsProgramThere), Is.EqualTo((false, true)));
    }
}
