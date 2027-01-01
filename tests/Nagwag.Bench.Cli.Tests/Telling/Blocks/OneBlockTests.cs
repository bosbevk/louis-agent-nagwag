namespace Nagwag.Bench.Cli.Tests.Telling.Blocks;

/// <summary>
/// While the AI is awake, what the sensors notice is one block for each event, and never a loose line. The times are
/// those of the first evening on the real Eye, whose two sensors don't go off together.
/// </summary>
public sealed class OneBlockTests
{
    private const string Both = "18:00:00 The motion sensor and the radar noticed something";
    private const string BothNobody = $"{Both}: nobody, both agree";

    /// <summary>The radar joins two seconds after the motion sensor, before the photo has its answer.</summary>
    [Test]
    public async Task ARadarThatJoinsLater_StandsInTheSameLine()
    {
        await using var evening = new SensorEvening();
        evening.Motion(at: 0);
        evening.Radar(at: 2.002, of: 0);
        evening.Nobody(at: 6.644, photo: 2.045);

        await evening.UntilSaidAsync(BothNobody);
    }

    /// <summary>Six more movements with nobody there, the radar at one of them, give no line at all.</summary>
    [Test]
    public async Task SensorsThatGoOnWithNobodyThere_GiveOneLine()
    {
        await using var evening = new SensorEvening();
        evening.Motion(at: 0);
        evening.Radar(at: 2.002, of: 0);
        evening.Nobody(at: 6.644, photo: 2.045);
        evening.Motion(at: 8.105);
        evening.TurnOver(at: 8.268, of: 0);
        evening.Motion(at: 12.667);
        evening.Nobody(at: 14.753, photo: 10.963);
        evening.TurnOver(at: 16.572, of: 8.105);
        evening.Motion(at: 19.599);
        evening.Nobody(at: 25.607, photo: 21.462);
        evening.TurnOver(at: 27.569, of: 12.667);
        evening.Motion(at: 32.167);
        evening.Nobody(at: 37.358, photo: 32.711);
        evening.TurnOver(at: 39.590, of: 19.599);
        evening.Nobody(at: 47.715, photo: 42.711);
        evening.TurnOver(at: 48.857, of: 32.167);
        evening.Motion(at: 50.507);
        evening.Radar(at: 52.846, of: 50.507);
        evening.Motion(at: 57.813);
        evening.Nobody(at: 58.334, photo: 54.210);
        evening.TurnOver(at: 59.861, of: 50.507);
        evening.Motion(at: 64.055);
        evening.Nobody(at: 67.366, photo: 63.459);
        evening.TurnOver(at: 68.585, of: 57.813);
        evening.Nobody(at: 74.926, photo: 71.458);
        evening.TurnOver(at: 76.074, of: 64.055);
        evening.PassTo(200);

        await evening.UntilSaidAsync(BothNobody);
    }

    /// <summary>
    /// Ten minutes in which the motion sensor goes off every few seconds, the radar joins now and then, and the answers
    /// come late, out of order, and at times from the Looking agent alone.
    /// </summary>
    [Test]
    public async Task TenMinutesOfSensorsWithNobodyThere_GiveOneLine()
    {
        await using var evening = new SensorEvening();
        double[] gaps = [3.1, 14, 4.2, 9.3, 3.8, 6.9];
        evening.Motion(at: 0);
        evening.OnlyTheModelSeesNobody(at: 5, photo: 2);
        evening.Nobody(at: 9, photo: 7);
        var (at, before) = (9.5, 0d);
        for (var i = 0; at < 590; i++)
        {
            if (i % 3 == 0) evening.EndVisit();
            evening.Motion(at);
            if (i % 4 == 0) evening.Radar(at + 1, of: at);
            if (i % 2 == 0) evening.Nobody(at + 1.5, photo: at - 1);
            else evening.OnlyTheModelSeesNobody(at + 1.5, photo: at - 4);
            evening.TurnOver(at + 2, of: before);
            (before, at) = (at, at + gaps[i % gaps.Length]);
        }

        evening.Nobody(at: 598, photo: 596);

        await evening.UntilSaidAsync("18:00:00 The motion sensor noticed something: nobody, both agree");
    }

    /// <summary>Words about a photo from before the line above them say so.</summary>
    [Test]
    public async Task WordsOfAnOlderPhoto_SayThatTheyAre()
    {
        await using var evening = new SensorEvening();
        evening.Motion(at: 0);
        evening.Nobody(at: 2, photo: 1);
        evening.Words("A white car is in the middle.", photo: 3);
        evening.Words("A red car is on the left.", photo: 2);

        await evening.UntilSaidAsync("18:00:00 The motion sensor noticed something: nobody, both agree",
            "18:00:03  A white car is in the middle.",
            "18:00:02  A moment earlier: A red car is on the left.");
    }

    /// <summary>A line that stands can't be changed any more, so a sensor that joins it then is left out.</summary>
    [Test]
    public async Task ASensorThatJoinsAfterTheLine_IsLeftOut()
    {
        await using var evening = new SensorEvening();
        evening.Motion(at: 0);
        evening.Nobody(at: 1, photo: 0.1);
        evening.Radar(at: 2, of: 0);
        evening.PassTo(60);

        await evening.UntilSaidAsync("18:00:00 The motion sensor noticed something: nobody, both agree");
    }

    /// <summary>A second movement in the wait goes with the first, and somebody in its photo is told as ever.</summary>
    [Test]
    public async Task ASecondMovementInTheWait_LeavesTheFirstItsEnd()
    {
        await using var evening = new SensorEvening();
        evening.Motion(at: 0);
        evening.Radar(at: 2, of: 0);
        evening.EndVisit();
        evening.Motion(at: 4);
        evening.Nobody(at: 6, photo: 2.1);
        evening.Somebody(at: 9, photo: 4.2);

        await evening.UntilSaidAsync(BothNobody, """
                                                 18:00:04 The motion sensor noticed something
                                                 ├ RF-DETR         1 person
                                                 └ Looking agent   1 person
                                                 """.ReplaceLineEndings("\n"));
    }

    /// <summary>
    /// With nobody to look, each event keeps its line, and what was only counted is told in the same words.
    /// </summary>
    [Test]
    public async Task WithNobodyToLook_NoOlderSentenceComesBack()
    {
        await using var evening = new SensorEvening();
        evening.Lines.GiveUp();
        for (var at = 0; at < 1500; at += 5) evening.Motion(at);
        evening.PassTo(3000);

        var texts = await evening.SaidAsync();
        Assert.That(texts, Has.Length.GreaterThan(2));
        Assert.That(texts, Has.All.Match("^18:[0-9]{2}:[0-9]{2} The motion sensor noticed something[.]$"));
    }

    /// <summary>Quiet takes back what still waits for its photo, and its answer stands alone.</summary>
    [Test]
    public async Task Quiet_DropsWhatStillWaits()
    {
        await using var evening = new SensorEvening();
        evening.Motion(at: 0);
        evening.Told.Quiet();
        evening.PassTo(60);

        var texts = await evening.SaidAsync();
        Assert.That(texts, Has.Length.EqualTo(1));
        Assert.That(texts[0], Does.Not.Contain("noticed something"));
    }
}
