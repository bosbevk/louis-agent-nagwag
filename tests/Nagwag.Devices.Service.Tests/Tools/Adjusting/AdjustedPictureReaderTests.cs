using System.Text.Json;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Service.Tools.Adjusting;

namespace Nagwag.Devices.Service.Tests.Tools.Adjusting;

/// <summary>
/// What a caller sends for a picture with settings of its own is read strictly: each mistake is refused in its own
/// words, and what passes is exactly what was asked for.
/// </summary>
public class AdjustedPictureReaderTests
{
    /// <summary>What every refusal ends with.</summary>
    private const string NoPicture = "No picture was taken.";

    /// <summary>Words the refusals of a part outside the view share.</summary>
    private const string OutsideView =
        " reaches outside the view.\nEvery value is a share from 0 to 1, and left with width, and top with height, " +
        "are at most 1 together.\n";

    /// <summary>A name that isn't exactly one of the tool's is refused wherever it stands, a null one too.</summary>
    [TestCase("""{"zoom":2}""", "zoom")]
    [TestCase("""{"zoom":null}""", "zoom")]
    [TestCase("""{"Focus":{"mode":"held"}}""", "Focus")]
    [TestCase("""{"focus":{"Mode":"held"}}""", "focus.Mode")]
    [TestCase("""{"focus":{"mode":"held","left":0.1}}""", "focus.left")]
    [TestCase("""{"focus":{"mode":"automatic","window":{"left":0,"top":0,"width":1,"height":1,"x":0}}}""",
        "focus.window.x")]
    [TestCase("""{"picture":{"area":{"left":0,"top":0,"width":1,"height":1,"right":1}}}""", "picture.area.right")]
    [TestCase("""{"picture":{"height":600}}""", "picture.height")]
    [TestCase("""{"light":{"gain":2}}""", "light.gain")]
    [TestCase("""{"finish":{"contrast":2}}""", "finish.contrast")]
    [TestCase("""{"a\u0000b\nc":1}""", "a b c")]
    public void AnUnknownName_IsRefused(string call, string named) =>
        AssertRefused(call, $"This tool has no value named \"{named}\". {NoPicture}");

    /// <summary>A value of the wrong kind is refused by the kind it has to be. A number as text is a text.</summary>
    [TestCase("""{"focus":"held"}""", "focus has to be a group of named values, not \"held\".")]
    [TestCase("""{"focus":{"mode":1}}""", "focus.mode has to be a text, not \"1\".")]
    [TestCase("""{"focus":{"mode":"at_distance","lens_dioptres":"2.5"}}""",
        "focus.lens_dioptres has to be a number, not \"2.5\".")]
    [TestCase("""{"focus":{"mode":"automatic","range":true}}""", "focus.range has to be a text, not \"true\".")]
    [TestCase("""{"focus":{"mode":"automatic","window":[0,0,1,1]}}""",
        "focus.window has to be a group of named values, not \"[0,0,1,1]\".")]
    [TestCase("""{"picture":{"area":{"left":"0","top":0,"width":1,"height":1}}}""",
        "picture.area.left has to be a number, not \"0\".")]
    [TestCase("""{"picture":{"width":800.5}}""", "picture.width has to be a whole number, not \"800.5\".")]
    [TestCase("""{"light":{"ev":"1"}}""", "light.ev has to be a number, not \"1\".")]
    [TestCase("""{"finish":{"sharpness":{}}}""", "finish.sharpness has to be a number, not \"{}\".")]
    public void AValueOfTheWrongKind_IsRefused(string call, string words) =>
        AssertRefused(call, $"{words} {NoPicture}");

    /// <summary>A word that is no choice is refused with the choices there are, by letter case too.</summary>
    [TestCase("""{"focus":{"mode":"Held"}}""",
        "focus.mode can't be \"Held\", only one of: held, automatic, at_distance.")]
    [TestCase("""{"focus":{"mode":"held, automatic"}}""",
        "focus.mode can't be \"held, automatic\", only one of: held, automatic, at_distance.")]
    [TestCase("""{"focus":{"mode":"automatic","range":"near"}}""",
        "focus.range can't be \"near\", only one of: normal, macro, full.")]
    [TestCase("""{"focus":{"mode":"automatic","speed":"slow"}}""",
        "focus.speed can't be \"slow\", only one of: normal, fast.")]
    public void AnUnknownChoice_IsRefused(string call, string words) => AssertRefused(call, $"{words} {NoPicture}");

    /// <summary>A focus says how by its mode, so one without it is refused, and one that is null as well.</summary>
    [Test]
    public void AFocusWithNoMode_IsRefused([Values("{}", """{"mode":null}""", """{"range":"full"}""")] string focus) =>
        AssertRefused($$"""{"focus":{{focus}}}""",
            $"focus needs a mode, one of: held, automatic, at_distance. {NoPicture}");

    /// <summary>A value that goes with another mode is refused, never dropped, whatever stands in it.</summary>
    [TestCase("automatic", "\"lens_dioptres\":2", "lens_dioptres", "at_distance")]
    [TestCase("held", "\"lens_dioptres\":2", "lens_dioptres", "at_distance")]
    [TestCase("held", "\"window\":{\"left\":0,\"top\":0,\"width\":1,\"height\":1}", "window", "automatic")]
    [TestCase("held", "\"range\":7", "range", "automatic")]
    [TestCase("at_distance", "\"speed\":\"fast\",\"lens_dioptres\":2", "speed", "automatic")]
    public void AValueOfAnotherMode_IsRefused(string mode, string value, string named, string rightMode) =>
        AssertRefused($$$"""{"focus":{"mode":"{{{mode}}}",{{{value}}}}}""",
            $"focus.{named} doesn't go with the mode {mode}, only with {rightMode}. {NoPicture}");

    /// <summary>A distance without its number, and a part with only three of its four, are refused.</summary>
    [TestCase("""{"focus":{"mode":"at_distance"}}""", "The mode at_distance needs focus.lens_dioptres.")]
    [TestCase("""{"focus":{"mode":"automatic","window":{"left":0,"top":0,"width":1}}}""",
        "focus.window.height is missing. A part needs its left, top, width and height.")]
    [TestCase("""{"picture":{"area":{"left":null,"top":0,"width":1,"height":1}}}""",
        "picture.area.left is missing. A part needs its left, top, width and height.")]
    public void WhatHasToBeThere_IsRefusedWhenMissing(string call, string words) =>
        AssertRefused(call, $"{words} {NoPicture}");

    /// <summary>The refusal of a distance names this camera's own reach, not every camera's.</summary>
    [TestCase(5, 6, "focus.lens_dioptres can't be 6, only 0 to 5, which is from far away to 0.2 m.")]
    [TestCase(10, 10.1, "focus.lens_dioptres can't be 10.1, only 0 to 10, which is from far away to 0.1 m.")]
    [TestCase(10, -1, "focus.lens_dioptres can't be -1, only 0 to 10, which is from far away to 0.1 m.")]
    public void ADistancePastThisCamerasReach_IsRefusedWithIt(double reach, double asked, string words)
    {
        var limits = new PictureLimits(new LensReach(reach));
        var call = FormattableString.Invariant(
            $$$"""{"focus":{"mode":"at_distance","lens_dioptres":{{{asked}}}}}""");

        AssertRefused(call, $"{words}\n{NoPicture}", limits);
    }

    /// <summary>A part outside the view, too small or too high, or a number past its limit is refused.</summary>
    [TestCase("""{"focus":{"mode":"automatic","window":{"left":0.6,"top":0,"width":0.5,"height":1}}}""",
        $"focus.window{OutsideView}")]
    [TestCase("""{"picture":{"area":{"left":0,"top":-0.1,"width":0.5,"height":0.5}}}""",
        $"picture.area{OutsideView}")]
    [TestCase("""{"picture":{"area":{"left":0,"top":0.5,"width":0.5,"height":0.6}}}""", $"picture.area{OutsideView}")]
    [TestCase("""{"picture":{"area":{"left":0,"top":0,"width":1e999,"height":0.5}}}""", $"picture.area{OutsideView}")]
    [TestCase("""{"focus":{"mode":"automatic","window":{"left":0,"top":0,"width":0.009,"height":0.5}}}""",
        "focus.window has to be at least 0.01 of the view wide and high. It is 0.009 by 0.5. ")]
    [TestCase("""{"picture":{"area":{"left":0,"top":0,"width":0.5,"height":0.079}}}""",
        "picture.area has to be at least 0.08 of the view wide and high. It is 0.5 by 0.079. ")]
    [TestCase("""{"picture":{"width":367}}""", "picture.width can't be 367 pixels, only 368 to 2304. ")]
    [TestCase("""{"picture":{"width":2305}}""", "picture.width can't be 2305 pixels, only 368 to 2304. ")]
    [TestCase("""{"picture":{"area":{"left":0,"top":0,"width":0.1,"height":1},"width":368}}""",
        "A picture of this part would be 2064 pixels high at that width, and 1296 is the most.\n" +
        "Ask for a smaller picture.width, or leave it out. ")]
    [TestCase("""{"picture":{"area":{"left":0,"top":0.5,"width":1,"height":0.08},"width":368}}""",
        "A picture of this part would be 32 pixels high at that width, and 64 is the least.\n" +
        "Ask for a larger picture.width, or leave it out. ")]
    [TestCase("""{"picture":{"width":1535}}""",
        "picture.width can't be 1535 pixels, only a multiple of 16. The nearest are 1520 and 1536.\n")]
    [TestCase("""{"picture":{"width":369}}""",
        "picture.width can't be 369 pixels, only a multiple of 16. The nearest are 368 and 384.\n")]
    [TestCase("""{"picture":{"width":2303}}""",
        "picture.width can't be 2303 pixels, only a multiple of 16. The nearest are 2288 and 2304.\n")]
    [TestCase("""{"light":{"ev":-3.1}}""", "light.ev can't be -3.1, only -3 to 3. ")]
    [TestCase("""{"light":{"ev":3.1}}""", "light.ev can't be 3.1, only -3 to 3. ")]
    [TestCase("""{"finish":{"sharpness":-0.1}}""", "finish.sharpness can't be -0.1, only 0 to 4. ")]
    [TestCase("""{"finish":{"sharpness":4.1}}""", "finish.sharpness can't be 4.1, only 0 to 4. ")]
    public void AValuePastItsLimit_IsRefused_NeverMovedInside(string call, string words) =>
        AssertRefused(call, $"{words}{NoPicture}");

    /// <summary>A value at its very limit is taken, so each refusal just past it is the limit's own.</summary>
    [TestCase("""{"focus":{"mode":"at_distance","lens_dioptres":0}}""")]
    [TestCase("""{"focus":{"mode":"at_distance","lens_dioptres":10}}""")]
    [TestCase("""{"focus":{"mode":"automatic","window":{"left":0.9,"top":0.99,"width":0.1,"height":0.01}}}""")]
    [TestCase("""{"picture":{"area":{"left":0.92,"top":0,"width":0.08,"height":0.08},"width":368}}""")]
    [TestCase("""{"picture":{"width":2304}}""")]
    [TestCase("""{"picture":{"area":{"left":0,"top":0,"width":0.1,"height":1}}}""")]
    [TestCase("""{"picture":{"area":{"left":0,"top":0.5,"width":1,"height":0.08},"width":1072}}""")]
    [TestCase("""{"picture":{"area":{"left":0,"top":0.5,"width":1,"height":0.08}}}""")]
    [TestCase("""{"light":{"ev":-3}}""")]
    [TestCase("""{"light":{"ev":3}}""")]
    [TestCase("""{"finish":{"sharpness":0}}""")]
    [TestCase("""{"finish":{"sharpness":4}}""")]
    public void AValueAtItsLimit_IsTaken_AndTheCameraAllowsIt(string call)
    {
        var request = Read(call);

        Assert.That(request, Is.Not.EqualTo(PictureRequest.Usual), "what was sent was dropped");
        Assert.That(PictureLimits.Provisional.Allows(request), Is.True);
    }

    /// <summary>
    /// Of two mistakes the same one is named, in whatever order they were sent: a name first, the outer one before the
    /// inner, then the mode, a value of another mode, a wrong kind and at last a limit.
    /// </summary>
    [TestCase("\"zoom\":1", "\"focus\":{\"x\":1}", "no value named \"zoom\"")]
    [TestCase("\"b\":1", "\"a\":1", "no value named \"a\"")]
    [TestCase("\"focus\":{\"mode\":\"x\"}", "\"light\":{\"x\":1}", "no value named \"light.x\"")]
    [TestCase("\"focus\":{\"mode\":\"x\"}", "\"light\":{\"ev\":\"1\"}", "focus.mode can't be")]
    [TestCase("\"focus\":{\"mode\":\"held\",\"range\":\"x\"}", "\"light\":{\"ev\":\"1\"}", "focus.range doesn't go")]
    [TestCase("\"finish\":{\"sharpness\":\"1\"}", "\"light\":{\"ev\":\"1\"}", "light.ev has to be")]
    [TestCase("\"finish\":{\"sharpness\":\"1\"}", "\"light\":{\"ev\":9}", "finish.sharpness has to be")]
    [TestCase("\"finish\":{\"sharpness\":9}", "\"light\":{\"ev\":9}", "light.ev can't be")]
    public void OfTwoMistakes_TheSameOneIsNamed_InEitherOrder(string first, string second, string words)
    {
        var refusal = FindRefusal($$"""{{{first}},{{second}}}""");

        Assert.That(refusal, Does.Contain(words));
        Assert.That(FindRefusal($$"""{{{second}},{{first}}}"""), Is.EqualTo(refusal));
    }

    /// <summary>With nothing asked it is the camera's usual picture, and null is the same as left out.</summary>
    [TestCase(null)]
    [TestCase("{}")]
    [TestCase("""{"focus":null,"picture":null,"light":null,"finish":null}""")]
    [TestCase("""{"picture":{},"light":{},"finish":{}}""")]
    [TestCase("""{"focus":{"mode":"held","range":null,"speed":null,"window":null,"lens_dioptres":null}}""")]
    [TestCase("""{"picture":{"area":null,"width":null},"light":{"ev":null},"finish":{"sharpness":null}}""")]
    public void NothingAsked_IsTheUsualPicture(string? call) =>
        Assert.That(Read(call), Is.EqualTo(PictureRequest.Usual));

    /// <summary>Every value reaches its place in the request, each different, so none stands in for another.</summary>
    [Test]
    public void EveryValueSent_ReachesTheRequest()
    {
        var request = Read("""
            {
              "focus": {
                "mode": "automatic", "range": "macro", "speed": "fast",
                "window": { "left": 0.1, "top": 0.2, "width": 0.3, "height": 0.4 }
              },
              "picture": { "area": { "left": 0.15, "top": 0.25, "width": 0.35, "height": 0.45 }, "width": 800 },
              "light": { "ev": -0.7 },
              "finish": { "sharpness": 1.5 }
            }
            """);

        var asked = new PictureRequest
        {
            Focus = new PictureFocus.Automatic(FocusRange.Macro, FocusSpeed.Fast)
            {
                Window = new ViewArea(0.1, 0.2, 0.3, 0.4)
            },
            Framing = new PictureFraming
            {
                Area = new ViewArea(0.15, 0.25, 0.35, 0.45),
                Width = 800
            },
            Light = new PictureLight { Ev = -0.7 },
            Finish = new PictureFinish { Sharpness = 1.5 }
        };
        Assert.That(request, Is.EqualTo(asked));
    }

    /// <summary>
    /// A search with nothing more said is of the normal range and speed, and its window is left to the camera, which
    /// takes the part shown.
    /// </summary>
    [Test]
    public void ASearchWithNothingMoreSaid_IsTheUsualSearch() =>
        Assert.That(Read("""{"focus":{"mode":"automatic"}}""").Focus,
            Is.EqualTo(new PictureFocus.Automatic(FocusRange.Normal, FocusSpeed.Normal)));

    /// <summary>A name sent twice counts by its last value, so nothing hides behind the first.</summary>
    [Test]
    public void ANameSentTwice_CountsByItsLastValue()
    {
        Assert.That(Read("""{"light":{"ev":"1","ev":2}}""").Light.Ev, Is.EqualTo(2));
        Assert.That(FindRefusal("""{"light":{"ev":2,"ev":9}}"""), Does.StartWith("light.ev can't be 9"));
    }

    /// <summary>
    /// Half a character, which no reader can take for a text, is refused as any other mistake, in a name or a value.
    /// </summary>
    [TestCase("""{"focus":{"mode":"\ud800"}}""", """{"mode":"\ud800"}""")]
    [TestCase("""{"focus":{"\ud800":1}}""", """{"\ud800":1}""")]
    [TestCase("""{"focus":"\ud800"}""", "\"\\ud800\"")]
    public void HalfACharacter_IsRefused(string call, string sent) =>
        AssertRefused(call, $"focus has to be a group of named values, not \"{sent}\". {NoPicture}");

    /// <summary>What was sent is said back for at most a hundred letters.</summary>
    [Test]
    public void WhatWasSent_IsSaidBackCutShort()
    {
        var hundred = new string('a', 100);

        AssertRefused($$"""{"{{hundred}}b":1}""", $"This tool has no value named \"{hundred}\". {NoPicture}");
    }

    /// <summary>This call is refused in exactly these words, on the Eye's own limits unless others are given.</summary>
    private static void AssertRefused(string call, string words, PictureLimits? limits = null) =>
        Assert.That(FindRefusal(call, limits), Is.EqualTo(words));

    /// <summary>The picture this call asks for, which has nothing wrong with it.</summary>
    private static PictureRequest Read(string? call)
    {
        var isRead = AdjustedPictureReader.TryRead(Sent(call), PictureLimits.Provisional, out var request,
            out var refusal);
        Assert.That(isRead, Is.True, refusal);
        return request!;
    }

    /// <summary>What the caller hears, or nothing when his call is taken.</summary>
    private static string? FindRefusal(string call, PictureLimits? limits = null)
    {
        AdjustedPictureReader.TryRead(Sent(call), limits ?? PictureLimits.Provisional, out _, out var refusal);
        return refusal;
    }

    /// <summary>A call's arguments as the MCP server hands them on.</summary>
    private static Dictionary<string, JsonElement>? Sent(string? call) =>
        call is null ? null : JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(call);
}
