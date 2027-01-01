namespace Nagwag.Bench.Cli.Tests.Telling.Played;

/// <summary>
/// Whole evenings with the facts the sensors and the models gave, held letter for letter to what the person reads. No
/// sentence in them is made anywhere but in the program.
/// </summary>
public sealed class EveningTests
{
    /// <summary>
    /// Somebody comes and goes, told as a story. All that the sensors go on noticing with nobody there is no news.
    /// </summary>
    [Test]
    public async Task SomebodyWalksPast_ReadsLikeAStory()
    {
        await using var evening = await Evenings.SomebodyWalksPastAsync();

        Assert.That(evening.Screen.Draw(80), Is.EqualTo("""

            ● 21:04:50  The motion sensor noticed something: nobody, both agree
              A blue van is parked on the right.

            ● 21:05:56  The motion sensor noticed something
              ├ RF-DETR         1 person, 89% sure
              └ Looking agent   1 person · A person in a green coat and a cap is standing
                                beside a fence
              Somebody in a green jacket is walking along the path, in the middle. Want to
              see it?

            ● 21:06:12  They are gone. I didn't see which way they went.

            ● 21:11  It is quiet again. Nobody came back.

            """));
    }

    /// <summary>
    /// The finder has one, the short answer two, and the full reading lists two and counts three. The doubt stays at
    /// two, in one line, and once nobody is there one line says that they are gone.
    /// </summary>
    [Test]
    public async Task TwoPeopleOfWhomTheFinderSeesOne_StayADoubt()
    {
        await using var evening = await Evenings.TwoPeopleAsync();

        Assert.That(evening.Screen.Draw(80), Is.EqualTo("""

            ● 20:49:35  The motion sensor and the radar noticed something
              ├ RF-DETR         1 person, 88% sure
              └ Looking agent   2 people · a red tractor, parked
              I see 1 person, maybe 2. One is crossing the yard, in the middle, and one is
              walking along the path, on the right. Want to see it?
              A red tractor is parked on the left.

            ● 20:49:51  They are gone. I didn't see which way they went.

            ● 20:54  It is quiet again. Nobody came back.

            """));
    }

    /// <summary>
    /// Photos that show the same person again say nothing. Once the sensors go quiet the person reads that they are
    /// still there, and never that it is quiet.
    /// </summary>
    [Test]
    public async Task SomebodyWhoStays_IsToldToBeStillThere()
    {
        await using var evening = await Evenings.SomebodyStaysAsync();

        Assert.That(evening.Screen.Draw(80), Is.EqualTo("""

            ● 20:10:02  The motion sensor noticed something
              ├ RF-DETR         1 person, 91% sure
              └ Looking agent   1 person · A person in a red jacket is standing in the
                                garden
              Somebody in a red jacket is standing in the middle. Want to see it?

            ● 20:10:20  They are still there, standing in the middle.

            """));
    }

    /// <summary>
    /// A visit from its beginning to its end: they come, open the gate and leave. They are looked for once more when
    /// the sensors are quiet, so it ends with them gone and then with quiet.
    /// </summary>
    [Test]
    public async Task AWholeVisit_EndsWithGoneAndQuiet()
    {
        await using var evening = await Evenings.AWholeVisitAsync();

        Assert.That(evening.Screen.Draw(80), Is.EqualTo("""

            ● 19:20:00  The motion sensor noticed something
              ├ RF-DETR         1 person, 92% sure
              └ Looking agent   1 person · A person in a grey coat is walking along the
                                path
              Somebody in a grey jacket is walking along the path, in the middle. Want to
              see it?

            ● 19:20:08  They seem to be trying a gate, a door or a car: opening the gate.
                        Want to see it?

            ● 19:20:14  They are gone. I didn't see which way they went.

            ● 19:25  It is quiet again. Nobody came back.

            """));
    }

    /// <summary>What may have been a person has its end in the same visit, though the sensors are quiet.</summary>
    [Test]
    public async Task MaybeSomebody_HasAnEnd()
    {
        await using var evening = await Evenings.MaybeSomebodyAsync();

        Assert.That(evening.Screen.Draw(80), Is.EqualTo("""

            ● 19:40:00  The motion sensor noticed something
              ├ RF-DETR         1 person, 81% sure
              └ Looking agent   nobody · a garden with bushes
              Maybe a person, in the middle. I'm still looking.

            ● 19:41:09  I no longer see what may have been a person.

            """));
    }

    /// <summary>A gate the model calls a vehicle in every photo is none, since the finder has none there.</summary>
    [Test]
    public async Task AGateLikeAVehicle_IsNeverTold()
    {
        await using var evening = await Evenings.AGateLikeAVehicleAsync();

        var screen = evening.Screen.Draw(80);

        Assert.That(screen,
            Does.Contain("Somebody in a black jacket is walking along the path").And.Contain("They are gone."));
        Assert.That(screen, Does.Not.Contain("orange is").And.Not.Contain("vehicle").IgnoreCase);
    }

    /// <summary>
    /// A car that comes, stops and drives off is told of three times, and never as gone after that. It reads the same
    /// however long this computer works on an answer, since the evening's own time stands still meanwhile.
    /// </summary>
    [TestCase(0)]
    [TestCase(150)]
    public async Task ACarThatArrives_IsToldUntilItDrivesOff(int worksFor)
    {
        await using var evening = await Evenings.ACarArrivesAsync(TimeSpan.FromMilliseconds(worksFor));

        Assert.That(evening.Screen.Draw(80), Is.EqualTo("""

            ● 20:30:04  The motion sensor noticed something: nobody, both agree
              A green car is driving along the path, on the right.

            ● 20:30:11  The green car is parked on the left now.

            ● 20:33:05  The green car is driving away, on the left.

            """));
    }

    /// <summary>A second photo in a row that never comes is told, and nothing is said after the first.</summary>
    [Test]
    public async Task APhotoThatNeverComes_IsTold()
    {
        await using var evening = await Evenings.NoPhotoComesAsync();

        Assert.That(evening.Screen.Draw(80), Is.EqualTo("""

            ● 18:12:02  The motion sensor noticed something

            ! 18:12:40  No photo came. Check the camera.

            """));
    }
}
