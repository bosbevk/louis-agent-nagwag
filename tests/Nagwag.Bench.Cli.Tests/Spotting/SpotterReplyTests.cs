using System.Text.Json;
using Nagwag.Bench.Cli.Spotting.Wire;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;

namespace Nagwag.Bench.Cli.Tests.Spotting;

/// <summary>The text the spotter answers with. One that can't be read is a failure, and never an empty photo.</summary>
public sealed class SpotterReplyTests
{
    private static readonly PhotoToSpot Photo =
        new(17, new PictureToRead(new byte[] { 1 }, Strip: null), takenAt: null);

    /// <summary>What it looks like, so a log or a replay of it can be read by a person.</summary>
    [Test]
    public void AnAnswerWithNoBox_IsWrittenInFull()
    {
        var text = SpotterReply.Write(new Spotted(17, null, [], CallsForALook: false, SpotterCare.AllPieces));

        Assert.That(text, Is.EqualTo("""{"boxes":[],"calls_for_a_look":false,"care":"all_pieces"}"""));
    }

    /// <summary>Whatever is missing, wrong, extra or cut off, no answer comes of it.</summary>
    [TestCase("")]
    [TestCase("null")]
    [TestCase("I see nobody.")]
    [TestCase("{}")]
    [TestCase("""{"calls_for_a_look":false,"care":"all_pieces"}""", TestName = "NoBoxesNamed")]
    [TestCase("""{"boxes":null,"calls_for_a_look":false,"care":"all_pieces"}""", TestName = "BoxesOfNothing")]
    [TestCase("""{"boxes":[null],"calls_for_a_look":false,"care":"all_pieces"}""", TestName = "ABoxOfNothing")]
    [TestCase("""{"boxes":[],"calls_for_a_look":false,"care":"all_pieces","nobody":true}""", TestName = "OneTooMany")]
    [TestCase("""{"boxes":[],"calls_for_a_look":false,"care":""", TestName = "CutOff")]
    [TestCase("""
              {"boxes":[{"kind":"ghost","area":{"left":0,"top":0,"width":1,"height":1},"score":0.5}],
               "calls_for_a_look":false,"care":"all_pieces"}
              """, TestName = "AnUnknownKind")]
    [TestCase("""
              {"boxes":[{"kind":"person","area":{"left":0.5,"top":0,"width":1,"height":1},"score":0.5}],
               "calls_for_a_look":false,"care":"all_pieces"}
              """, TestName = "APlaceOutsideTheView")]
    [TestCase("""
              {"boxes":[{"kind":"person","area":{"left":0,"top":0,"width":1,"height":1},"score":1.5}],
               "calls_for_a_look":false,"care":"all_pieces"}
              """, TestName = "AScoreOverOne")]
    public void AReplyThatCantBeRead_IsAFailure(string text) =>
        Assert.That(() => SpotterReply.Read(text, Photo), Throws.InstanceOf<JsonException>());
}
