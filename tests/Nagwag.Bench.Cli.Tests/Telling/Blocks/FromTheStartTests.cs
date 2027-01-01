namespace Nagwag.Bench.Cli.Tests.Telling.Blocks;

/// <summary>
/// A sensor that says yes in its very first reading is told of only when somebody or something is there. One that says
/// it later is told of as ever.
/// </summary>
public sealed class FromTheStartTests
{
    /// <summary>Nobody in the photo leaves both sensors of the start unsaid, whoever looked at it.</summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task NobodyAtTheStart_IsNotSaid(bool bothLooked)
    {
        await using var evening = new SensorEvening();
        evening.Motion(at: 0, isFromTheStart: true);
        evening.Radar(at: 1, of: 0, isFromTheStart: true);
        if (bothLooked) evening.Nobody(at: 4, photo: 2);
        else evening.OnlyTheModelSeesNobody(at: 4, photo: 2);
        evening.PassTo(60);

        await evening.UntilSaidAsync();
    }

    /// <summary>The same when the photo has its answer before the sensor's line comes.</summary>
    [Test]
    public async Task ALineThatComesAfterItsPhoto_IsNotSaidEither()
    {
        await using var evening = new SensorEvening();
        evening.Nobody(at: 1, photo: 1);
        evening.MotionOfBefore(at: 2, began: 0.5, isFromTheStart: true);
        evening.PassTo(60);

        await evening.UntilSaidAsync();
    }

    /// <summary>Somebody who stands there at the start is told of at once, with the sensor.</summary>
    [Test]
    public async Task SomebodyAtTheStart_IsToldAsEver()
    {
        await using var evening = new SensorEvening();
        evening.Motion(at: 0, isFromTheStart: true);
        evening.Somebody(at: 4, photo: 2);

        await evening.UntilSaidAsync("""
                                     18:00:00 The motion sensor noticed something
                                     ├ RF-DETR         1 person
                                     └ Looking agent   1 person
                                     """.ReplaceLineEndings("\n"));
    }

    /// <summary>Something else in the photo of the start, such as a car, is told with the photo's own time.</summary>
    [Test]
    public async Task ACarAtTheStart_IsTold()
    {
        await using var evening = new SensorEvening();
        evening.Motion(at: 0, isFromTheStart: true);
        evening.Nobody(at: 2, photo: 1);
        evening.Words("A white car is in the middle.", photo: 3);

        await evening.UntilSaidAsync("18:00:03  A white car is in the middle.");
    }

    /// <summary>A yes that comes after a no is told as ever, also when one photo answers both.</summary>
    [Test]
    public async Task ALaterYes_IsToldAsEver([Values] bool comesInTheSamePhoto)
    {
        await using var evening = new SensorEvening();
        evening.Motion(at: 0, isFromTheStart: true);
        if (!comesInTheSamePhoto) evening.Nobody(at: 2, photo: 1);
        evening.EndVisit();
        evening.Motion(at: 5);
        evening.Nobody(at: 7, photo: 6);

        await evening.UntilSaidAsync("18:00:05 The motion sensor noticed something: nobody, both agree");
    }

    /// <summary>A radar that says yes after a no joins the start, and the line of both is told.</summary>
    [Test]
    public async Task ARadarThatJoinsLater_IsToldAsEver()
    {
        await using var evening = new SensorEvening();
        evening.Motion(at: 0, isFromTheStart: true);
        evening.Radar(at: 2, of: 0);
        evening.Nobody(at: 4, photo: 3);

        await evening.UntilSaidAsync("18:00:00 The motion sensor and the radar noticed something: nobody, both agree");
    }

    /// <summary>When nobody could look, somebody may be there, so the sensor's line comes alone.</summary>
    [Test]
    public async Task WithNoAnswer_TheSensorsLineComes()
    {
        await using var evening = new SensorEvening();
        evening.Motion(at: 0, isFromTheStart: true);
        evening.PassTo(60);

        await evening.UntilSaidAsync("18:00:00 The motion sensor noticed something.");
    }
}
