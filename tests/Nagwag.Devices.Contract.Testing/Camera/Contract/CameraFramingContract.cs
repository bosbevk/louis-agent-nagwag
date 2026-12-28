using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Testing.Camera.Rigs;

namespace Nagwag.Devices.Contract.Testing.Camera.Contract;

/// <summary>
/// What every camera keeps of a picture's framing, light and finish: it shows the part asked for and says how many
/// pixels of it are real, takes the light and the sharpness as asked, says nothing it wasn't told and refuses past its
/// limits with nothing begun. Each check runs on a rig of its own, which whoever runs it makes and lets go.
/// </summary>
public static class CameraFramingContract
{
    /// <summary>How long a capture may take: the device's own deadline for one, by default.</summary>
    private static readonly TimeSpan CaptureWait = TimeSpan.FromSeconds(10);

    /// <summary>How long a health check may take: the device service's check deadline, as it is by default.</summary>
    private static readonly TimeSpan CheckWait = TimeSpan.FromSeconds(5);

    /// <summary>A small part near the middle, with 553 of the sensor's pixels across and 311 down.</summary>
    private static readonly ViewArea Small = new(0.4, 0.4, 0.12, 0.12);

    /// <summary>A quarter of the view's width and all of its height.</summary>
    private static readonly ViewArea Tall = new(0.25, 0, 0.25, 1);

    /// <summary>All of the view's width and the least of its height, 64 pixels high from a width of 1414.</summary>
    private static readonly ViewArea Thin = new(0, 0.5, 1, 0.08);

    /// <summary>Every check a camera's framing must pass, each a case under its own name.</summary>
    public static IEnumerable<TestCaseData> Cases =>
    [
        new TestCaseData<Func<ICameraFramingRig, Task>>(APart_ComesAsWideAsItsRealPixels)
            .SetName(nameof(APart_ComesAsWideAsItsRealPixels)),
        new TestCaseData<Func<ICameraFramingRig, Task>>(APicture_ComesAsWideAsAsked_OrNoWiderThanTheWidest)
            .SetName(nameof(APicture_ComesAsWideAsAsked_OrNoWiderThanTheWidest)),
        new TestCaseData<Func<ICameraFramingRig, Task>>(LightAndSharpness_AreAskedFor_AndExposureAndGainComeBack)
            .SetName(nameof(LightAndSharpness_AreAskedFor_AndExposureAndGainComeBack)),
        new TestCaseData<Func<ICameraFramingRig, Task>>(AfterAPictureOfItsOwn_TheNextUsualOne_IsAsBefore)
            .SetName(nameof(AfterAPictureOfItsOwn_TheNextUsualOne_IsAsBefore)),
        new TestCaseData<Func<ICameraFramingRig, Task>>(WhatTheCameraDidNotSay_IsNotKnown_AndThePictureStillComes)
            .SetName(nameof(WhatTheCameraDidNotSay_IsNotKnown_AndThePictureStillComes)),
        new TestCaseData<Func<ICameraFramingRig, Task>>(AtEitherEndOfItsLimits_APictureIsTaken)
            .SetName(nameof(AtEitherEndOfItsLimits_APictureIsTaken)),
        new TestCaseData<Func<ICameraFramingRig, Task>>(PastItsLimits_APictureIsRefused_AndNothingIsBegun)
            .SetName(nameof(PastItsLimits_APictureIsRefused_AndNothingIsBegun))
    ];

    /// <summary>A part with no width asked for comes back as wide as its real pixels, never stretched.</summary>
    public static async Task APart_ComesAsWideAsItsRealPixels(ICameraFramingRig rig)
    {
        var framing = await FramingOfAsync(rig, new PictureFraming { Area = Small });

        var itsOwnPixels = new PixelSize(553, 311);
        Assert.That(framing, Is.EqualTo(new FramingReading(Small, itsOwnPixels, itsOwnPixels)));
    }

    /// <summary>
    /// The whole view and a large part come no wider than the widest picture, and a tall part no higher than the
    /// highest. A part asked for wider than its real pixels comes as wide as that, each in its part's own shape.
    /// </summary>
    public static async Task APicture_ComesAsWideAsAsked_OrNoWiderThanTheWidest(ICameraFramingRig rig)
    {
        var whole = await FramingOfAsync(rig, new PictureFraming());
        var half = await FramingOfAsync(rig, new PictureFraming { Area = new ViewArea(0.25, 0.25, 0.5, 0.5) });
        var large = await FramingOfAsync(rig, new PictureFraming { Area = new ViewArea(0, 0, 0.75, 0.75) });
        var flat = await FramingOfAsync(rig, new PictureFraming { Area = new ViewArea(0.25, 0.5, 0.5, 0.25) });
        var stretched = await FramingOfAsync(rig, new PictureFraming { Area = Small, Width = 1536 });
        var tall = await FramingOfAsync(rig, new PictureFraming { Area = Tall });

        Assert.Multiple(() =>
        {
            Assert.That((tall.RealPixels, tall.Size),
                Is.EqualTo((new PixelSize(1152, 2592), new PixelSize(576, 1296))));
            Assert.That((whole.RealPixels, whole.Size),
                Is.EqualTo((new PixelSize(4608, 2592), new PixelSize(2304, 1296))));
            Assert.That((half.RealPixels, half.Size),
                Is.EqualTo((new PixelSize(2304, 1296), new PixelSize(2304, 1296))));
            Assert.That((large.RealPixels, large.Size),
                Is.EqualTo((new PixelSize(3456, 1944), new PixelSize(2304, 1296))));
            Assert.That(flat.Size, Is.EqualTo(new PixelSize(2304, 648)));
            Assert.That((stretched.RealPixels, stretched.Size),
                Is.EqualTo((new PixelSize(553, 311), new PixelSize(1536, 864))));
        });
    }

    /// <summary>A darker, sharper picture reaches the hardware as asked, and says how it was exposed.</summary>
    public static async Task LightAndSharpness_AreAskedFor_AndExposureAndGainComeBack(ICameraFramingRig rig)
    {
        var exposed = new LightReading(TimeSpan.FromMilliseconds(43), 1.5);
        rig.SetLight(exposed);
        var darker = new PictureRequest
        {
            Light = new PictureLight { Ev = -0.7 },
            Finish = new PictureFinish { Sharpness = 1.5 }
        };

        var frame = await CaptureAsync(rig, darker);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Asked[^1], Is.EqualTo(darker));
            Assert.That(frame.Reading.Light, Is.EqualTo(exposed));
        });
    }

    /// <summary>Nothing of a close-up is left in the next usual picture.</summary>
    public static async Task AfterAPictureOfItsOwn_TheNextUsualOne_IsAsBefore(ICameraFramingRig rig)
    {
        var closeUp = new PictureRequest
        {
            Framing = new PictureFraming { Area = Small, Width = 1536 },
            Light = new PictureLight { Ev = -0.7 },
            Finish = new PictureFinish { Sharpness = 1.5 }
        };

        var before = (await CaptureAsync(rig, PictureRequest.Usual)).Reading;
        await CaptureAsync(rig, closeUp);
        var after = (await CaptureAsync(rig, PictureRequest.Usual)).Reading;

        Assert.Multiple(() =>
        {
            Assert.That(after, Is.EqualTo(before));
            Assert.That(rig.Asked[^1], Is.EqualTo(PictureRequest.Usual));
        });
    }

    /// <summary>
    /// A camera that says nothing of the framing or the light still gives a whole picture, and neither is worked out
    /// from what was asked.
    /// </summary>
    public static async Task WhatTheCameraDidNotSay_IsNotKnown_AndThePictureStillComes(ICameraFramingRig rig)
    {
        rig.SayNothingOfFraming();
        rig.SetLight(LightReading.NotSaid);

        var frame = await CaptureAsync(rig, new PictureRequest { Framing = new PictureFraming { Area = Small } });

        Assert.Multiple(() =>
        {
            Assert.That(frame.Reading.Framing, Is.EqualTo(FramingReading.NotSaid));
            Assert.That(frame.Reading.Light, Is.EqualTo(LightReading.NotSaid));
            Assert.That(IsWhole(frame), Is.True);
        });
    }

    /// <summary>The smallest and the largest of each setting are taken.</summary>
    public static async Task AtEitherEndOfItsLimits_APictureIsTaken(ICameraFramingRig rig)
    {
        PictureRequest[] atAnEnd =
        [
            Framed(new ViewArea(0.92, 0.92, 0.08, 0.08), null),
            Framed(null, 368),
            Framed(null, 2304),
            Framed(Tall, 576),
            Framed(Thin, 1414),
            Lit(-3),
            Lit(3),
            Finished(0),
            Finished(4)
        ];

        foreach (var request in atAnEnd)
            await CaptureAsync(rig, request);

        Assert.That(rig.Asked.TakeLast(atAnEnd.Length), Is.EqualTo(atAnEnd));
    }

    /// <summary>
    /// A setting just past either of its ends, or no finite number, is refused by the camera itself, naming the
    /// request, never moved inside. Its hardware hears nothing, its module stays well and the next picture comes.
    /// </summary>
    public static async Task PastItsLimits_APictureIsRefused_AndNothingIsBegun(ICameraFramingRig rig)
    {
        PictureRequest[] past =
        [
            Framed(new ViewArea(0, 0, 0.079, 0.5), null),
            Framed(new ViewArea(0, 0, 0.5, 0.079), null),
            Framed(null, 367),
            Framed(null, 2305),
            Framed(Tall, 577),
            Framed(Thin, 1413),
            Framed(Thin, 368),
            Lit(-3.1),
            Lit(3.1),
            Lit(double.NaN),
            Lit(double.PositiveInfinity),
            Finished(-0.1),
            Finished(4.1),
            Finished(double.NaN),
            Finished(double.PositiveInfinity)
        ];
        int before = rig.Asked.Count;

        var refusals = new List<string?>();
        foreach (var request in past)
            refusals.Add(await RefusedNamingAsync(rig, request));
        int after = rig.Asked.Count;
        var health = await rig.Camera.CheckHealthAsync(CancellationToken.None).WaitAsync(CheckWait);
        var next = await CaptureAsync(rig, PictureRequest.Usual);

        Assert.Multiple(() =>
        {
            Assert.That(refusals, Is.EqualTo(Enumerable.Repeat("request", past.Length)));
            Assert.That(after, Is.EqualTo(before));
            Assert.That(health, Does.Contain(PartHealth.Ok(DevicePart.CameraModule)));
            Assert.That(IsWhole(next), Is.True);
        });
    }

    /// <summary>A request for this part of the view at this width.</summary>
    private static PictureRequest Framed(ViewArea? area, int? width) =>
        new() { Framing = new PictureFraming { Area = area, Width = width } };

    /// <summary>A request for a picture this much lighter.</summary>
    private static PictureRequest Lit(double ev) => new() { Light = new PictureLight { Ev = ev } };

    /// <summary>A request for a picture this sharp.</summary>
    private static PictureRequest Finished(double sharpness) =>
        new() { Finish = new PictureFinish { Sharpness = sharpness } };

    /// <summary>One capture, which fails the test when it never ends, so no test hangs without a name.</summary>
    private static Task<CameraFrame> CaptureAsync(ICameraFramingRig rig, PictureRequest request) =>
        rig.Camera.CaptureAsync(request, CancellationToken.None).WaitAsync(CaptureWait);

    /// <summary>What the camera says of the framing of a picture framed like this.</summary>
    private static async Task<FramingReading> FramingOfAsync(ICameraFramingRig rig, PictureFraming framing) =>
        (await CaptureAsync(rig, new PictureRequest { Framing = framing })).Reading.Framing;

    /// <summary>The argument the camera refused a request over, or none when it gave a picture.</summary>
    private static async Task<string?> RefusedNamingAsync(ICameraFramingRig rig, PictureRequest request)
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
    private static bool IsWhole(CameraFrame frame) => frame.Jpeg.Span is [0xFF, 0xD8, .., 0xFF, 0xD9];
}
