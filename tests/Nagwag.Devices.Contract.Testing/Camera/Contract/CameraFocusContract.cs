using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Testing.Camera.Rigs;

namespace Nagwag.Devices.Contract.Testing.Camera.Contract;

/// <summary>
/// What every camera keeps of a picture's focus: it takes each picture as it was asked for, says of each its own
/// reading, and refuses a lens sent past its reach on its own, with nothing begun and its module still well. Each check
/// runs on a rig of its own, which whoever runs it makes and lets go.
/// </summary>
public static class CameraFocusContract
{
    /// <summary>How long a capture may take: the device's own deadline for one, by default.</summary>
    private static readonly TimeSpan CaptureWait = TimeSpan.FromSeconds(10);

    /// <summary>How long a health check may take: the device service's check deadline, as it is by default.</summary>
    private static readonly TimeSpan CheckWait = TimeSpan.FromSeconds(5);

    /// <summary>A search over all the lens can reach, at its usual speed.</summary>
    private static readonly PictureRequest Search =
        new() { Focus = new PictureFocus.Automatic(FocusRange.Full, FocusSpeed.Normal) };

    /// <summary>How far past an end of the reach a refused distance lies.</summary>
    private const double JustPast = 0.1;

    /// <summary>Every check a camera's focus must pass, each a case under its own name.</summary>
    public static IEnumerable<TestCaseData> Cases =>
    [
        new TestCaseData<Func<ICameraFocusRig, Task>>(EachPicture_ComesBackWithItsOwnReading)
            .SetName(nameof(EachPicture_ComesBackWithItsOwnReading)),
        new TestCaseData<Func<ICameraFocusRig, Task>>(EachReading_GivesTheFocusScore_OrNone)
            .SetName(nameof(EachReading_GivesTheFocusScore_OrNone)),
        new TestCaseData<Func<ICameraFocusRig, Task>>(AFocusNotFoundOrNotSaid_ComesBackAsThat_WithAWholePicture)
            .SetName(nameof(AFocusNotFoundOrNotSaid_ComesBackAsThat_WithAWholePicture)),
        new TestCaseData<Func<ICameraFocusRig, Task>>(AtEitherEndOfItsReach_APictureIsTaken)
            .SetName(nameof(AtEitherEndOfItsReach_APictureIsTaken)),
        new TestCaseData<Func<ICameraFocusRig, Task>>(PastItsReach_APictureIsRefused_AndNothingIsBegun)
            .SetName(nameof(PastItsReach_APictureIsRefused_AndNothingIsBegun)),
        new TestCaseData<Func<ICameraFocusRig, Task>>(EachSearch_IsAskedForWithItsOwnRangeSpeedAndWindow)
            .SetName(nameof(EachSearch_IsAskedForWithItsOwnRangeSpeedAndWindow))
    ];

    /// <summary>
    /// A held picture, a search, one at a distance and a held one again each come back with their own reading, so
    /// nothing of one picture is left in the next.
    /// </summary>
    public static async Task EachPicture_ComesBackWithItsOwnReading(ICameraFocusRig rig)
    {
        rig.EndSearches(FocusResult.Found, 2.6);
        rig.SetFocusScore(9672);

        var held = await ReadingOfAsync(rig, PictureRequest.Usual);
        var search = await ReadingOfAsync(rig, Search);
        var atDistance = await ReadingOfAsync(rig, At(4.5));
        var heldAgain = await ReadingOfAsync(rig, PictureRequest.Usual);

        Assert.Multiple(() =>
        {
            Assert.That(held.Focus, Is.EqualTo(FocusResult.Held));
            Assert.That(LensPartOf(search), Is.EqualTo(new PictureReading(2.6, FocusResult.Found, 9672)));
            Assert.That(LensPartOf(atDistance), Is.EqualTo(new PictureReading(4.5, FocusResult.Held, 9672)));
            Assert.That(held.LensDioptres, Is.Not.EqualTo(2.6).And.Not.EqualTo(4.5));
            Assert.That(heldAgain, Is.EqualTo(held));
        });
    }

    /// <summary>A held picture and a search each give the score the camera has, and none when it has none.</summary>
    public static async Task EachReading_GivesTheFocusScore_OrNone(ICameraFocusRig rig)
    {
        rig.SetFocusScore(812);
        int?[] scored = [await ScoreOfAsync(rig, PictureRequest.Usual), await ScoreOfAsync(rig, Search)];
        rig.SetFocusScore(null);
        int?[] unscored = [await ScoreOfAsync(rig, PictureRequest.Usual), await ScoreOfAsync(rig, Search)];

        Assert.Multiple(() =>
        {
            Assert.That(scored, Is.EqualTo(new int?[] { 812, 812 }));
            Assert.That(unscored, Is.EqualTo(new int?[] { null, null }));
        });
    }

    /// <summary>
    /// A search that found nothing, and one the camera says nothing of, each come back as that with a whole picture,
    /// and the camera is well: only its sharpness is in doubt.
    /// </summary>
    public static async Task AFocusNotFoundOrNotSaid_ComesBackAsThat_WithAWholePicture(ICameraFocusRig rig)
    {
        rig.EndSearches(FocusResult.NotFound, 3);
        var notFound = await CaptureAsync(rig, Search);
        rig.EndSearches(FocusResult.NotSaid, null);
        var notSaid = await CaptureAsync(rig, Search);
        var module = await ModuleHealthOfAsync(rig);

        Assert.Multiple(() =>
        {
            Assert.That(LensPartOf(notFound.Reading),
                Is.EqualTo(new PictureReading(3, FocusResult.NotFound, null)));
            Assert.That(LensPartOf(notSaid.Reading), Is.EqualTo(PictureReading.NotSaid));
            Assert.That(IsWhole(notFound), Is.True);
            Assert.That(IsWhole(notSaid), Is.True);
            Assert.That(module, Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
        });
    }

    /// <summary>A lens sent far away, and one sent as near as it reaches, each give a picture there.</summary>
    public static async Task AtEitherEndOfItsReach_APictureIsTaken(ICameraFocusRig rig)
    {
        double nearest = rig.Camera.Limits.Lens.NearestDioptres;

        var far = await ReadingOfAsync(rig, At(0));
        var near = await ReadingOfAsync(rig, At(nearest));

        Assert.That((far.LensDioptres, near.LensDioptres), Is.EqualTo(((double?)0, (double?)nearest)));
    }

    /// <summary>
    /// A lens sent past either end of its reach, or to no finite distance, is refused by the camera itself, naming the
    /// request. Its hardware hears nothing, its module stays well and the next picture comes.
    /// </summary>
    public static async Task PastItsReach_APictureIsRefused_AndNothingIsBegun(ICameraFocusRig rig)
    {
        double nearest = rig.Camera.Limits.Lens.NearestDioptres;
        double[] past =
            [-JustPast, nearest + JustPast, double.NaN, double.PositiveInfinity, double.NegativeInfinity];
        int before = rig.Asked.Count;

        var refusals = new List<string?>();
        foreach (double distance in past)
            refusals.Add(await RefusedNamingAsync(rig, At(distance)));
        int after = rig.Asked.Count;
        var module = await ModuleHealthOfAsync(rig);
        var next = await CaptureAsync(rig, PictureRequest.Usual);

        Assert.Multiple(() =>
        {
            Assert.That(refusals, Is.EqualTo(Enumerable.Repeat("request", past.Length)));
            Assert.That(after, Is.EqualTo(before));
            Assert.That(module, Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
            Assert.That(IsWhole(next), Is.True);
        });
    }

    /// <summary>Two searches that differ in range, speed and window each reach the hardware as asked.</summary>
    public static async Task EachSearch_IsAskedForWithItsOwnRangeSpeedAndWindow(ICameraFocusRig rig)
    {
        var near = new PictureFocus.Automatic(FocusRange.Macro, FocusSpeed.Fast)
        {
            Window = new ViewArea(0.1, 0.2, 0.3, 0.4)
        };
        var anywhere = new PictureFocus.Automatic(FocusRange.Full, FocusSpeed.Normal)
        {
            Window = new ViewArea(0.5, 0.6, 0.25, 0.15)
        };

        await CaptureAsync(rig, new PictureRequest { Focus = near });
        await CaptureAsync(rig, new PictureRequest { Focus = anywhere });

        Assert.That(rig.Asked.TakeLast(2).Select(request => request.Focus),
            Is.EqualTo(new PictureFocus[] { near, anywhere }));
    }

    /// <summary>A request for a picture with the lens sent to this distance.</summary>
    private static PictureRequest At(double lensDioptres) =>
        new() { Focus = new PictureFocus.AtDistance(lensDioptres) };

    /// <summary>One capture, which fails the test when it never ends, so no test hangs without a name.</summary>
    private static Task<CameraFrame> CaptureAsync(ICameraFocusRig rig, PictureRequest request) =>
        rig.Camera.CaptureAsync(request, CancellationToken.None).WaitAsync(CaptureWait);

    /// <summary>What a reading says of the lens alone, without the framing and the light.</summary>
    private static PictureReading LensPartOf(PictureReading reading) =>
        reading with { Framing = FramingReading.NotSaid, Light = LightReading.NotSaid };

    /// <summary>What the camera says of a picture asked for like this.</summary>
    private static async Task<PictureReading> ReadingOfAsync(ICameraFocusRig rig, PictureRequest request) =>
        (await CaptureAsync(rig, request)).Reading;

    /// <summary>The focus score of a picture asked for like this.</summary>
    private static async Task<int?> ScoreOfAsync(ICameraFocusRig rig, PictureRequest request) =>
        (await ReadingOfAsync(rig, request)).FocusScore;

    /// <summary>The argument the camera refused a request over, or none when it gave a picture.</summary>
    private static async Task<string?> RefusedNamingAsync(ICameraFocusRig rig, PictureRequest request)
    {
        try
        {
            await CaptureAsync(rig, request);
            return null;
        }
        catch (ArgumentOutOfRangeException refused)
        {
            return refused.ParamName;
        }
    }

    /// <summary>Whether a picture is a whole JPEG, from its first marker to its last.</summary>
    private static bool IsWhole(CameraFrame frame) =>
        frame.Jpeg.Span is [0xFF, 0xD8, .., 0xFF, 0xD9];

    /// <summary>What the camera's health says of its module now.</summary>
    private static async Task<PartHealth> ModuleHealthOfAsync(ICameraFocusRig rig)
    {
        var health = await rig.Camera.CheckHealthAsync(CancellationToken.None).WaitAsync(CheckWait);
        return health.Single(part => part.Part == DevicePart.CameraModule);
    }
}
