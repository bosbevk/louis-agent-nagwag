using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Spotting.Boxes;
using static Nagwag.Bench.Cli.Tests.Telling.Played.PlayedPhoto;

namespace Nagwag.Bench.Cli.Tests.Telling.Played;

/// <summary>What the sensors noticed and the models answered on some made-up evenings, played to the end.</summary>
internal static class Evenings
{
    private static readonly string Van = Vehicle("blue van", "park beside the fence", "right", "blue");

    /// <summary>
    /// Nobody, somebody who walks past, and quiet, while the sensors go on noticing now and then. The model writes the
    /// one person down twice, and the finder takes a bush for an animal once.
    /// </summary>
    public static async Task<PlayedEvening> SomebodyWalksPastAsync()
    {
        var walker = Somebody("walk along path", colour: "green");
        var evening = new PlayedEvening("21:04:50.10",
            Empty("21:04:51.81", "21:04:56.0", "21:04:56.8", Van),
            new PlayedPhoto("21:05:58.16", "21:06:02.3", "21:06:03.9", 1,
                "A person in a green coat and a cap is standing beside a fence")
            {
                Boxes = [Found(SpottedKind.Person, 0.89)],
                Persons = [walker, walker],
                Others = [Van]
            },
            Empty("21:06:06.84", "21:06:10.2", "21:06:11.3", Van),
            Empty("21:06:12.97", "21:06:16.37", "21:06:17.3", Van),
            Empty("21:06:21.91", "21:06:25.4", "21:06:26.6", Van),
            Empty("21:08:27.00", "21:08:30.2", "21:08:37.2"),
            Empty("21:08:38.91", "21:08:42.1", "21:08:42.3"),
            Empty("21:08:45.00", "21:08:48.2", "21:08:48.3"),
            new PlayedPhoto("21:08:50.01", "21:08:53.9", "21:09:01.5", 0, "a garden with bushes")
            {
                Boxes = [Found(SpottedKind.Animal, 0.5)]
            },
            Empty("21:10:18.70", "21:10:22.2", "21:10:22.3"),
            Empty("21:10:23.93", "21:10:27.3", "21:10:28.7", Van),
            Empty("21:10:34.08", "21:10:37.4", "21:10:38.6", Van),
            Empty("21:12:19.07", "21:12:22.4", "21:12:23.7", Van),
            Empty("21:12:25.29", "21:12:28.9", "21:12:30.5", Van),
            Empty("21:14:12.14", "21:14:15.4", "21:14:16.6", Van),
            Empty("21:14:18.22", "21:14:21.6", "21:14:23.0", Van),
            Empty("21:15:41.70", "21:15:45.0", "21:15:46.4", Van));

        await evening.MoveAsync("21:04:50.10");
        await evening.QuietAsync("21:04:56.7");
        await evening.MoveAsync("21:05:56.47");
        await evening.MoveAsync("21:06:01.49", NoticingSensors.Radar);
        await evening.JoinAsync("21:06:03.51", NoticingSensors.MotionSensor);
        await evening.QuietAsync("21:06:26.5");
        await evening.MoveAsync("21:08:25.31");
        await evening.MoveAsync("21:08:29.35");
        await evening.QuietAsync("21:08:42.2");
        await evening.MoveAsync("21:08:43.39");
        await evening.QuietAsync("21:09:01.4");
        await evening.MoveAsync("21:10:16.96");
        await evening.MoveAsync("21:10:28.02");
        await evening.QuietAsync("21:10:38.5");
        await evening.MoveAsync("21:12:15.64");
        await evening.MoveAsync("21:12:20.01");
        await evening.QuietAsync("21:12:30.4");
        await evening.MoveAsync("21:14:10.40");
        await evening.QuietAsync("21:14:22.9");
        await evening.MoveAsync("21:15:39.96");
        await evening.QuietAsync("21:15:46.3");
        await evening.PassUntilAsync("21:15:55.4");
        return evening;
    }

    /// <summary>
    /// Two people, of whom the finder sees one. The full reading lists both and a parked tractor, and counts three.
    /// </summary>
    public static async Task<PlayedEvening> TwoPeopleAsync()
    {
        var tractor = Vehicle("red tractor", "stands parked behind the shed", "left", "red");
        var evening = new PlayedEvening("20:49:35.84",
            new PlayedPhoto("20:49:37.59", "20:49:41.1", "20:49:43.0", 2, "a red tractor, parked")
            {
                Boxes = [Found(SpottedKind.Person, 0.88, left: 0.8)],
                Persons =
                [
                    Somebody("walks across the yard", colour: "yellow"),
                    Somebody("walks along the path", "right", colour: "grey")
                ],
                Others = [tractor],
                ReadPeople = 3
            },
            Empty("20:49:46.27", "20:49:49.2", "20:49:50.0"),
            Empty("20:49:51.90", "20:49:54.9", "20:49:55.7", tractor));

        await evening.MoveAsync("20:49:35.84", NoticingSensors.MotionSensor | NoticingSensors.Radar);
        await evening.QuietAsync("20:49:55.6");
        await evening.PassUntilAsync("20:55:26.3");
        return evening;
    }

    /// <summary>Somebody comes and stays where they are, and the sensors go quiet meanwhile.</summary>
    public static async Task<PlayedEvening> SomebodyStaysAsync()
    {
        var evening = new PlayedEvening("20:10:02",
            Standing("20:10:03.6", "20:10:07.1", "20:10:08.3", like: null),
            Standing("20:10:10.2", "20:10:13.5", "20:10:14.6", like: 1),
            Standing("20:10:16.4", "20:10:19.8", "20:10:20.9", like: 1));

        await evening.MoveAsync("20:10:02");
        await evening.MoveAsync("20:10:12", NoticingSensors.Radar);
        // The third photo is the look for them once it is quiet.
        await evening.QuietAsync("20:10:14.5");
        await evening.PassUntilAsync("20:18");
        return evening;
    }

    /// <summary>
    /// A whole visit: somebody comes, goes to the gate and leaves. The sensors are quiet before a photo shows that.
    /// </summary>
    public static async Task<PlayedEvening> AWholeVisitAsync()
    {
        const string looks = "A person in a grey coat";
        var evening = new PlayedEvening("19:20:00",
            new PlayedPhoto("19:20:01.6", "19:20:05.0", "19:20:06.2", 1, $"{looks} is walking along the path")
            {
                Boxes = [Found(SpottedKind.Person, 0.92)],
                Persons = [Somebody("walks along the path", colour: "grey")]
            },
            new PlayedPhoto("19:20:08.0", "19:20:11.3", "19:20:12.5", 1, $"{looks} is opening the gate")
            {
                Boxes = [Found(SpottedKind.Person, 0.9)],
                Persons = [Somebody("opens the gate", "right", like: 1, colour: "grey")]
            },
            Empty("19:20:14.5", "19:20:17.7", "19:20:18.9"));

        await evening.MoveAsync("19:20:00");
        await evening.MoveAsync("19:20:07", NoticingSensors.Radar);
        // Their last photo is still being read then.
        await evening.QuietAsync("19:20:09");
        await evening.PassUntilAsync("19:26");
        return evening;
    }

    /// <summary>The finder is sure of a person whom the model doesn't see, and then neither sees one.</summary>
    public static async Task<PlayedEvening> MaybeSomebodyAsync()
    {
        var evening = new PlayedEvening("19:40:00",
            new PlayedPhoto("19:40:01.6", "19:40:05.0", "19:40:06.2", 0, "a garden with bushes")
            {
                Boxes = [Found(SpottedKind.Person, 0.81)]
            },
            Empty("19:40:08.2", "19:40:11.4", "19:40:12.5"),
            Empty("19:40:14.5", "19:40:17.7", "19:40:18.9"),
            Empty("19:40:20.5", "19:40:23.7", "19:40:24.9"));

        await evening.MoveAsync("19:40:00");
        await evening.QuietAsync("19:40:07");
        await evening.PassUntilAsync("19:46");
        return evening;
    }

    /// <summary>A car that comes, stops, and drives off again.</summary>
    /// <param name="worksFor">How long this computer works on each photo and answer, in real time.</param>
    public static async Task<PlayedEvening> ACarArrivesAsync(TimeSpan worksFor)
    {
        var parked = Vehicle("green car", "is parked", colour: "green", like: 1);
        var evening = new PlayedEvening("20:30:04",
            Empty("20:30:05.6", "20:30:08.9", "20:30:10.1",
                Vehicle("green car", "drives along the path", "right", "green")),
            Empty("20:30:11.8", "20:30:15.2", "20:30:16.4", parked),
            Empty("20:30:18.1", "20:30:21.3", "20:30:22.5", parked),
            Empty("20:33:05.7", "20:33:09.0", "20:33:10.2",
                Vehicle("green car", "drives away", colour: "green", like: 1)),
            Empty("20:33:11.9", "20:33:15.1", "20:33:16.2"),
            Empty("20:33:17.8", "20:33:21.0", "20:33:22.1"))
        {
            WorksFor = worksFor
        };

        await evening.MoveAsync("20:30:04");
        await evening.QuietAsync("20:30:22.4");
        await evening.MoveAsync("20:33:04");
        await evening.QuietAsync("20:33:22.0");
        await evening.PassUntilAsync("20:34");
        return evening;
    }

    /// <summary>Somebody walks past an orange gate, which the model takes for a vehicle in every photo.</summary>
    public static async Task<PlayedEvening> AGateLikeAVehicleAsync()
    {
        var gate = Vehicle("orange", "stands stationary in a clearing", "middle", "orange");
        var evening = new PlayedEvening("19:50:00",
            new PlayedPhoto("19:50:01.6", "19:50:05.0", "19:50:06.2", 1, "A person beside an orange gate")
            {
                Boxes = [Found(SpottedKind.Person, 0.9)],
                Persons = [Somebody("walks along the path")],
                Others = [gate],
                HasAGate = true
            },
            Empty("19:50:08.2", "19:50:11.4", "19:50:12.5", gate) with { HasAGate = true },
            Empty("19:50:14.5", "19:50:17.7", "19:50:18.9", gate) with { HasAGate = true });

        await evening.MoveAsync("19:50:00");
        await evening.QuietAsync("19:50:18.8");
        await evening.PassUntilAsync("19:56");
        return evening;
    }

    /// <summary>Something moves, and no photo ever comes.</summary>
    public static async Task<PlayedEvening> NoPhotoComesAsync()
    {
        var evening = new PlayedEvening("18:12:02",
            new PlayedPhoto("18:12:03", "18:12:04", "18:12:05", 0, "") { IsLost = true });

        await evening.MoveAsync("18:12:02");
        await evening.PassUntilAsync("18:12:40");
        return evening;
    }

    /// <summary>A photo with nobody in it, and with all else the model lists.</summary>
    private static PlayedPhoto Empty(string taken, string counted, string read, params string[] others) =>
        new(taken, counted, read, 0, "an empty garden") { Others = others };

    /// <summary>A photo of the one who stays.</summary>
    private static PlayedPhoto Standing(string taken, string counted, string read, int? like) =>
        new(taken, counted, read, 1, "A person in a red jacket is standing in the garden")
        {
            Boxes = [Found(SpottedKind.Person, 0.91)],
            Persons = [Somebody("standing", posture: "standing", like: like, colour: "red")]
        };
}
