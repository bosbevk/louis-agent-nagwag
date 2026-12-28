using System.Text.Json.Nodes;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Camera.Strip;

namespace Nagwag.Devices.Contract.Tests.Camera;

/// <summary>
/// What a program reads of a picture, as it stands in its link and as it is read back. It comes from outside, so what
/// can't be read is nothing.
/// </summary>
public class FrameReplyTests
{
    /// <summary>A picture is written exactly so, and read back as the same.</summary>
    [Test]
    public void APicture_IsWrittenAndReadBack()
    {
        var reading = new PictureReading(2.5, FocusResult.NotFound, 731)
        {
            Framing = new FramingReading(new ViewArea(0, 0, 0.5, 0.5), new PixelSize(2304, 1296), null),
            Light = new LightReading(TimeSpan.FromMilliseconds(20), 2)
        };
        var picture = new FrameReply(new DateTimeOffset(2026, 12, 6, 21, 30, 5, TimeSpan.Zero), new AimAngles(20, -5),
            IsAdjusted: true, reading, new StripReply(StripOutcome.PutOn, 61, 1296));

        var meta = picture.WriteMeta();

        var written = JsonNode.Parse("""
            {
              "nagwag/picture": {
                "takenAtUtc": "2026-12-06T21:30:05Z",
                "aim": { "panDegrees": 20, "tiltDegrees": -5 },
                "isAdjusted": true,
                "reading": {
                  "lensDioptres": 2.5,
                  "focus": "not_found",
                  "focusScore": 731,
                  "framing": {
                    "shown": { "left": 0, "top": 0, "width": 0.5, "height": 0.5 },
                    "realPixels": { "width": 2304, "height": 1296 },
                    "size": null
                  },
                  "light": { "exposureTime": "00:00:00.0200000", "gain": 2 }
                },
                "strip": { "outcome": "put_on", "stripRows": 61, "photoRows": 1296 }
              }
            }
            """);
        Assert.That(JsonNode.DeepEquals(meta, written), Is.True, meta.ToJsonString());
        Assert.That(FrameReply.FindIn(meta), Is.EqualTo(picture));
    }

    /// <summary>A link that tells of no picture, or of one no camera could have taken, tells of none.</summary>
    [TestCase("{}")]
    [TestCase("""{"nagwag/picture":{"isAdjusted":true}}""")]
    [TestCase("""
        {"nagwag/picture":{"takenAtUtc":"2026-12-06T21:30:05Z","aim":null,"isAdjusted":false,
        "reading":{"lensDioptres":-1,"focus":"found","focusScore":null},
        "strip":{"outcome":"switched_off","stripRows":0,"photoRows":0}}}
        """)]
    [TestCase("""
        {"nagwag/picture":{"takenAtUtc":"2026-12-06T21:30:05Z","aim":null,"isAdjusted":false,
        "reading":{"lensDioptres":1,"focus":"found","focusScore":null,
        "framing":{"shown":null,"realPixels":null,"size":null},"light":{"exposureTime":null,"gain":null}},
        "strip":{"outcome":"put_on","stripRows":0,"photoRows":0}}}
        """)]
    public void WhatCantBeRead_IsNoPicture(string meta) =>
        Assert.That(FrameReply.FindIn(JsonNode.Parse(meta)!.AsObject()), Is.Null);
}
