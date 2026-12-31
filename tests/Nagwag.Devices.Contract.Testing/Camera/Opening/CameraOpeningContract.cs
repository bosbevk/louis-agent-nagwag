using Nagwag.Devices.Contract.Camera.HeldBack;
using Nagwag.Devices.Contract.Camera.Open;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Contract.Testing.Camera.Opening;

/// <summary>
/// What every camera that can be held open keeps while it is: its pictures come one after another, it has one owner and
/// one program, and nobody who reads slowly or asks for a photo of their own changes that.
/// </summary>
public static class CameraOpeningContract
{
    /// <summary>Every check of an open camera, each a case under its own name.</summary>
    public static IEnumerable<TestCaseData> Cases =>
    [
        Case(HeldOpen_ItGivesOnePictureAfterAnother_WithTheirTrueTimes),
        Case(CalledOffBeforeItsFirstPicture_NothingIsLeftOpen),
        Case(CalledOffAfterItsFirstPicture_ThePicturesGoOn),
        Case(OpenedWhileItIsHeld_TheSecondIsRefused_AndTheFirstGoesOn),
        Case(APhotoAskedForMeanwhile_ComesFromTheOpenCamera),
        Case(APhotoWithSettingsOfItsOwn_IsRefusedMeanwhile),
        Case(WhoeverReadsTooSlowly_MissesTheOldest),
        Case(WithItsModuleFailed_NothingIsOpened),
        Case(TooWarm_NothingIsOpened)
    ];

    /// <summary>
    /// The picture that opened it is the first one read, and each after it was taken half a second later and has bytes
    /// of its own.
    /// </summary>
    public static async Task HeldOpen_ItGivesOnePictureAfterAnother_WithTheirTrueTimes(ICameraOpeningRig rig)
    {
        var began = rig.Clock.GetUtcNow();
        var held = await HeldOpen.OpenAsync(rig);
        await HeldOpen.RunOnAsync(rig, held, pictures: 4);
        await held.LetGoAsync(LetGoWhy.Asked).WaitAsync(HeldOpen.Patience);

        var pictures = await HeldOpen.ReadToTheEndAsync(held);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Opener.CanStayOpen, Is.True);
            Assert.That(pictures.Select(picture => picture.TakenAtUtc),
                Is.EqualTo(Enumerable.Range(1, 5).Select(number => began + number * ICameraOpeningRig.Pace)));
            Assert.That(pictures.Select(picture => picture.Jpeg.Length), Is.All.GreaterThan(1000));
            Assert.That(rig.Openings, Is.EqualTo(1));
        });
    }

    /// <summary>Its opener gives up before a picture came, and hears so once the program is gone.</summary>
    public static async Task CalledOffBeforeItsFirstPicture_NothingIsLeftOpen(ICameraOpeningRig rig)
    {
        using var leaving = new CancellationTokenSource();
        var opening = rig.Opener.OpenAsync(HeldOpen.FarOff(rig), leaving.Token);
        await leaving.CancelAsync();

        Assert.That(await HeldOpen.OutcomeOfAsync(opening), Is.InstanceOf<OperationCanceledException>());
        Assert.That(rig.IsProgramThere, Is.False);
    }

    /// <summary>What called off the opening ends nothing once the camera is open.</summary>
    public static async Task CalledOffAfterItsFirstPicture_ThePicturesGoOn(ICameraOpeningRig rig)
    {
        using var leaving = new CancellationTokenSource();
        var opening = rig.Opener.OpenAsync(HeldOpen.FarOff(rig), leaving.Token);
        await rig.SendNextAsync();
        var held = await opening.WaitAsync(HeldOpen.Patience);

        await leaving.CancelAsync();
        await HeldOpen.RunOnAsync(rig, held, pictures: 2);

        Assert.That((held.Ended.IsCompleted, rig.IsProgramThere), Is.EqualTo((false, true)));
    }

    /// <summary>One owner holds it, so nobody else is given it, and the owner loses nothing by their asking.</summary>
    public static async Task OpenedWhileItIsHeld_TheSecondIsRefused_AndTheFirstGoesOn(ICameraOpeningRig rig)
    {
        var held = await HeldOpen.OpenAsync(rig);

        var second = await HeldOpen.OutcomeOfAsync(rig.Opener.OpenAsync(HeldOpen.FarOff(rig), CancellationToken.None));
        await HeldOpen.RunOnAsync(rig, held, pictures: 2);

        Assert.That(second, Is.TypeOf<InvalidOperationException>());
        Assert.That((held.Ended.IsCompleted, rig.Openings), Is.EqualTo((false, 1)));
    }

    /// <summary>
    /// A usual photo is the open camera's next picture. No other program is started for it, and the owner is given that
    /// picture too.
    /// </summary>
    public static async Task APhotoAskedForMeanwhile_ComesFromTheOpenCamera(ICameraOpeningRig rig)
    {
        var held = await HeldOpen.OpenAsync(rig);

        var asking = rig.Camera.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        await rig.SendNextAsync();
        var photo = await asking.WaitAsync(HeldOpen.Patience);
        await held.LetGoAsync(LetGoWhy.Asked).WaitAsync(HeldOpen.Patience);
        var pictures = await HeldOpen.ReadToTheEndAsync(held);

        Assert.That(pictures.Select(picture => picture.TakenAtUtc), Has.Exactly(2).Items);
        Assert.That(photo.TakenAtUtc, Is.EqualTo(pictures[^1].TakenAtUtc));
        Assert.That(rig.Openings, Is.EqualTo(1));
    }

    /// <summary>
    /// The open camera has its settings already, so a photo with others is refused as the caller's mistake. Nothing is
    /// held against the module, and the pictures go on.
    /// </summary>
    public static async Task APhotoWithSettingsOfItsOwn_IsRefusedMeanwhile(ICameraOpeningRig rig)
    {
        var held = await HeldOpen.OpenAsync(rig);
        var sharp = PictureRequest.Usual with
        {
            Focus = new PictureFocus.Automatic(FocusRange.Full, FocusSpeed.Normal)
        };

        var refused = await HeldOpen.OutcomeOfAsync(rig.Camera.CaptureAsync(sharp, CancellationToken.None));
        await HeldOpen.RunOnAsync(rig, held, pictures: 1);

        Assert.That(refused, Is.TypeOf<ArgumentOutOfRangeException>()
            .With.Property(nameof(ArgumentException.ParamName)).EqualTo("request"));
        Assert.That((await ModuleOfAsync(rig)).Condition, Is.EqualTo(PartCondition.Ok));
        Assert.That(held.Ended.IsCompleted, Is.False);
    }

    /// <summary>
    /// Nobody reads while more pictures come than may wait. The camera isn't held up, and the newest ones are there.
    /// </summary>
    public static async Task WhoeverReadsTooSlowly_MissesTheOldest(ICameraOpeningRig rig)
    {
        var began = rig.Clock.GetUtcNow();
        var held = await HeldOpen.OpenAsync(rig);
        await HeldOpen.RunOnAsync(rig, held, pictures: 14);
        await held.LetGoAsync(LetGoWhy.Asked).WaitAsync(HeldOpen.Patience);

        var pictures = await HeldOpen.ReadToTheEndAsync(held);

        Assert.That(OpenCameraLimits.MostWaiting, Is.EqualTo(10));
        Assert.That(pictures.Select(picture => picture.TakenAtUtc),
            Is.EqualTo(Enumerable.Range(6, 10).Select(number => began + number * ICameraOpeningRig.Pace)));
    }

    /// <summary>A camera that is known to have failed isn't opened, and says why.</summary>
    public static async Task WithItsModuleFailed_NothingIsOpened(ICameraOpeningRig rig)
    {
        rig.FailModule();
        await HeldOpen.OutcomeOfAsync(rig.Camera.CaptureAsync(PictureRequest.Usual, CancellationToken.None));

        var refused = await HeldOpen.OutcomeOfAsync(rig.Opener.OpenAsync(HeldOpen.FarOff(rig), CancellationToken.None));

        Assert.That(refused, Is.TypeOf<PartFailedException>()
            .With.Property(nameof(PartFailedException.Reason)).EqualTo((await ModuleOfAsync(rig)).Reason));
        Assert.That(rig.Openings, Is.Zero);
    }

    /// <summary>
    /// A camera that is too warm to be open is held back, which is no failure: its health says what it said before.
    /// </summary>
    public static async Task TooWarm_NothingIsOpened(ICameraOpeningRig rig)
    {
        rig.WarmUp();
        var before = await ModuleOfAsync(rig);

        var refused = await HeldOpen.OutcomeOfAsync(rig.Opener.OpenAsync(HeldOpen.FarOff(rig), CancellationToken.None));

        Assert.That(refused, Is.TypeOf<CameraHeldBackException>()
            .With.Property(nameof(CameraHeldBackException.Why)).EqualTo(HeldBackWhy.KeptClosed));
        Assert.That(await ModuleOfAsync(rig), Is.EqualTo(before));
        Assert.That(before, Is.EqualTo(new PartHealth(DevicePart.CameraModule, PartCondition.Degraded,
            PartReason.Overheated)));
        Assert.That(rig.Openings, Is.Zero);
    }

    /// <summary>What the camera's health says of its module now.</summary>
    internal static async Task<PartHealth> ModuleOfAsync(ICameraOpeningRig rig)
    {
        var health = await rig.Camera.CheckHealthAsync(CancellationToken.None).WaitAsync(HeldOpen.Patience);
        return health.Single(part => part.Part == DevicePart.CameraModule);
    }

    /// <summary>One check as a case under its own name.</summary>
    internal static TestCaseData Case(Func<ICameraOpeningRig, Task> check) =>
        new TestCaseData<Func<ICameraOpeningRig, Task>>(check).SetName(check.Method.Name);
}
