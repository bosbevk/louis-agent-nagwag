using Nagwag.Bench.Cli.Telling.Drawing;

namespace Nagwag.Bench.Cli.Tests.Telling.Drawing;

/// <summary>Where each printed row begins and breaks, and the approved colour of each part.</summary>
public sealed class ChatRowsTests
{
    private const string Found = "├ RF-DETR         1 person, 88% sure\n" +
                                 "└ Looking agent   1 person · a man in boots is walking along the road, with a bag";

    private const string Said = "Somebody is walking along the road, in the middle. Want to see it?";

    /// <summary>
    /// Rows break between two words, never before a comma, and go on under the words they belong to; in a narrow window
    /// a helper's go on under its name.
    /// </summary>
    [TestCase(40, """

                  ● 21:05:11  The motion sensor noticed
                              something
                    ├ RF-DETR         1 person, 88% sure
                    └ Looking agent   1 person · a man in
                      boots is walking along the road,
                      with a bag
                    Somebody is walking along the road,
                    in the middle. Want to see it?

                  """)]
    [TestCase(80, """

                  ● 21:05:11  The motion sensor noticed something
                    ├ RF-DETR         1 person, 88% sure
                    └ Looking agent   1 person · a man in boots is walking along the road, with a
                                      bag
                    Somebody is walking along the road, in the middle. Want to see it?

                  """)]
    [TestCase(120, """

                   ● 21:05:11  The motion sensor noticed something
                     ├ RF-DETR         1 person, 88% sure
                     └ Looking agent   1 person · a man in boots is walking along the road, with a bag
                     Somebody is walking along the road, in the middle. Want to see it?

                   """)]
    public void ABlock_FitsTheWindow(int width, string expected)
    {
        var words = $"21:05:11 The motion sensor noticed something.\n{Found}";
        var block = new ChatText(words) { Voice = ChatVoice.Sensor };
        var said = new ChatText(Said) { Hangs = true };

        Assert.That(Draw(block, width) + Draw(said, width), Is.EqualTo(expected));
    }

    /// <summary>A file gets whole rows, a word longer than a row is cut, and no word drives the terminal.</summary>
    [Test]
    public void OddTexts_StayWhole()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Draw($"21:05  {Said}", width: null), Is.EqualTo($"\n* 21:05  {Said}\n"));
            Assert.That(Draw("├ RF-DETR         nobody", width: null), Is.EqualTo("  - RF-DETR         nobody\n"));
            Assert.That(Draw("abcdefghijklmnopqrstuvwxyz", 20), Is.EqualTo("  abcdefghijklmnopq\n  rstuvwxyz\n"));
            Assert.That(Draw("a\e[2Jb", 80), Is.EqualTo("  a\\u001B[2Jb\n"));
            Assert.That(ChatRows.Fit("Photos are kept in C:\\events, for 7 days.\nTwo.", 30),
                Is.EqualTo("Photos are kept in C:\\events,\n  for 7 days.\nTwo."));
        });
    }

    /// <summary>Each part has the colour of the approved picture.</summary>
    [TestCase(ChatVoice.Sensor, "21:05:11 Noticed.", "\n\e[1;38;2;127;224;168m● 21:05:11  \e[0m" +
                                                      "\e[38;2;143;137;184mNoticed\e[0m\n")]
    [TestCase(ChatVoice.Sensor, Found, "\e[38;2;143;137;184m  ├ \e[0m\e[1;38;2;146;130;255mRF-DETR         \e[0m" +
                                       "\e[38;2;217;213;255m1 person, 88% sure\e[0m\n" +
                                       "\e[38;2;143;137;184m  └ \e[0m\e[1;38;2;146;130;255mLooking agent   \e[0m" +
                                       "\e[38;2;217;213;255m1 person · a man in boots is walking along the road, " +
                                       "with a bag\e[0m\n")]
    [TestCase(ChatVoice.Sure, "One.", "  \e[38;2;255;255;255mOne.\e[0m\n")]
    [TestCase(ChatVoice.Unsure, "Maybe.", "  \e[38;2;255;207;112mMaybe.\e[0m\n")]
    [TestCase(ChatVoice.Wrong, "18:12:05  Lost.", "\n\e[1;38;2;255;207;112m! 18:12:05  \e[0m" +
                                                  "\e[38;2;255;207;112mLost.\e[0m\n")]
    public void EachPart_HasItsColour(object voice, string words, string expected)
    {
        // The enum is the program's own, so a public test can't name it here.
        var text = new ChatText(words) { Voice = (ChatVoice)voice };

        Assert.That(Draw(text, 120, hasColour: true), Is.EqualTo(expected));
    }

    private static string Draw(ChatText text, int? width, bool hasColour = false) =>
        new ChatRows(new ChatColours(hasColour)).Draw(text, width).ReplaceLineEndings("\n");
}
