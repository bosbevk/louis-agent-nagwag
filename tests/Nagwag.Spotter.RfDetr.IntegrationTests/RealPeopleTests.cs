using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Testing.Spotting;
using Nagwag.Testing;

namespace Nagwag.Spotter.RfDetr.IntegrationTests;

/// <summary>
/// The real model finds the people on two of the pretend camera's night pictures, where a person looking at them sees
/// them. A model that loads and answers may still find nobody, which only this shows.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public sealed class RealPeopleTests
{
    /// <summary>
    /// How much of the place read by eye and the box, taken together, both must cover. The places were read by hand,
    /// so they are only about right.
    /// </summary>
    private const double AboutThere = 0.5;

    private RfDetrSpotter? _spotter;

    /// <summary>Makes a spotter for each test, so each starts at the first piece, or skips it.</summary>
    [SetUp]
    public async Task MakeTheSpotter()
    {
        SpotterFiles.SkipWithoutThem();
        _spotter = await RfDetrSpotterMaker.MakeAsync(
            SpotterFiles.Folder, new RfDetrLimits(), _ => { }, CancellationToken.None);
    }

    /// <summary>Lets the test's spotter go.</summary>
    [TearDown]
    public async Task LetItGo()
    {
        if (_spotter is not null)
            await _spotter.DisposeAsync();
    }

    /// <summary>The one person on the second picture has the only box of a person, about where they stand.</summary>
    [TestCase(SpotterCare.AllPieces)]
    [TestCase(SpotterCare.NextPiece)]
    public async Task OnePerson_IsFoundWhereTheyStand(SpotterCare care)
    {
        var people = await FindPeopleAsync("night-002.jpg", care);

        Assert.That(people, Has.Count.EqualTo(1));
        Assert.That(IsAbout(people[0], new ViewArea(0.448, 0.39, 0.047, 0.19)), Is.True, $"{people[0]}");
    }

    /// <summary>
    /// In the crowd on the third picture, a careful look finds each of these: people close by, and one small and far.
    /// </summary>
    [TestCase(0.758, 0.495, 0.068, 0.425, TestName = "InACrowd_TheOneInARedJacket_IsFound")]
    [TestCase(0.293, 0.510, 0.104, 0.448, TestName = "InACrowd_TheOneInATealShirt_IsFound")]
    [TestCase(0.609, 0.531, 0.078, 0.354, TestName = "InACrowd_TheOneInABlueTop_IsFound")]
    [TestCase(0.822, 0.530, 0.044, 0.177, TestName = "InACrowd_TheSmallOneFarOff_IsFound")]
    public async Task InACrowd_EachIsFound(double left, double top, double width, double height)
    {
        var people = await FindPeopleAsync("night-003.jpg", SpotterCare.AllPieces);

        Assert.That(
            people.Any(person => IsAbout(person, new ViewArea(left, top, width, height))), Is.True,
            string.Join(Environment.NewLine, people));
    }

    /// <summary>
    /// The pieces find people the whole view misses: the look whose piece lies over the right side sees more of them
    /// there than the looks before it, whose pieces lie elsewhere.
    /// </summary>
    [Test]
    public async Task APiece_FindsPeopleTheWholeViewMisses()
    {
        var onTheRight = new List<int>();
        for (var look = 0; look < 3; look++)
        {
            var people = await FindPeopleAsync("night-003.jpg", SpotterCare.NextPiece);
            onTheRight.Add(people.Count(person => person.Left >= 2.0 / 3));
        }

        TestContext.Out.WriteLine(string.Join(", ", onTheRight));
        Assert.That(onTheRight[2], Is.GreaterThan(Math.Max(onTheRight[0], onTheRight[1])));
    }

    /// <summary>Whether a box lies about where this person was seen by eye.</summary>
    private static bool IsAbout(ViewArea box, ViewArea seen)
    {
        var wide = Math.Min(box.Left + box.Width, seen.Left + seen.Width) - Math.Max(box.Left, seen.Left);
        var high = Math.Min(box.Top + box.Height, seen.Top + seen.Height) - Math.Max(box.Top, seen.Top);
        var both = Math.Max(0, wide) * Math.Max(0, high);
        return both >= AboutThere * ((box.Width * box.Height) + (seen.Width * seen.Height) - both);
    }

    /// <summary>The places of the people a look at this picture finds.</summary>
    private async Task<IReadOnlyList<ViewArea>> FindPeopleAsync(string name, SpotterCare care)
    {
        var file = RepositoryFolder.PathFromSource($"src/Nagwag.Devices.Emulators/Camera/Pictures/{name}");
        var picture = new PictureToRead(await File.ReadAllBytesAsync(file), Strip: null);
        var answer = await _spotter!.LookAsync(
            new PhotoToSpot(1, picture, SpotterPhotos.Taken, care), CancellationToken.None);

        return [.. ((Spotted)answer).Boxes.Where(box => box.Kind == SpottedKind.Person).Select(box => box.Area)];
    }
}
