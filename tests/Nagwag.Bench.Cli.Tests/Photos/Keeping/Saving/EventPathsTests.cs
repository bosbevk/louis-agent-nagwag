using Nagwag.Bench.Cli.Photos.Keeping.Saving;

namespace Nagwag.Bench.Cli.Tests.Photos.Keeping.Saving;

/// <summary>Where each file of an event lies, in a folder of now and in one of before.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class EventPathsTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("event-paths-").FullName;

    /// <summary>The folder goes, with whatever a test left in it.</summary>
    public void Dispose() => Directory.Delete(_folder, recursive: true);

    /// <summary>At the top of a new event lie only the story and the drawing, and the rest has its folders.</summary>
    [Test]
    public void ANewEvent_HasOnlyTheStoryAndTheDrawingAtTheTop()
    {
        var paths = EventPaths.OfNew(_folder);

        Assert.That(Relative(paths.Story, paths.ScenePicture, paths.WithBoxes(3), paths.Strip(3), paths.Photo(3),
            paths.Index, paths.Scenes, paths.SceneForModel), Is.EqualTo(new[]
        {
            "story.txt", "scene.svg", "with-boxes/photo-3.jpg", "strips/strip-3.jpg", "photos/photo-3.jpg",
            "agents/what-it-saw.json", "agents/scene.json", "agents/scene-for-model.svg"
        }));
        Assert.That(Relative([.. paths.Folders]), Is.EqualTo(new[] { "with-boxes", "strips", "photos", "agents" }));
    }

    /// <summary>A half written file never shows at the top, and two of one name don't clash.</summary>
    [Test]
    public void AHalfWrittenFile_LiesWithTheAgentsFiles()
    {
        var paths = EventPaths.OfNew(_folder);

        Assert.That(Relative(EventPathsOf(paths.Story), EventPathsOf(paths.Photo(3)), EventPathsOf(paths.WithBoxes(3))),
            Is.EqualTo(new[]
            {
                "agents/story.txt.saving", "agents/photos-photo-3.jpg.saving", "agents/with-boxes-photo-3.jpg.saving"
            }));

        string EventPathsOf(string file) => paths.SavingOf(file);
    }

    /// <summary>An event of before has all its files together, and is found by where its index lies.</summary>
    [Test]
    public void AnEventOfBefore_IsReadWhereItsFilesLie()
    {
        File.WriteAllText(Path.Combine(_folder, "what-it-saw.json"), "{}");

        var paths = EventPaths.Find(_folder)!;

        Assert.That(paths.IsOfBefore, Is.True);
        Assert.That(Relative(paths.Index, paths.Photo(2), paths.Scenes, paths.SceneForModel, paths.ScenePicture,
            paths.SavingOf(paths.Photo(2))), Is.EqualTo(new[]
        {
            "what-it-saw.json", "photo-2.jpg", "scene.json", "scene-for-model.svg", "scene.svg", "photo-2.jpg.saving"
        }));
        Assert.That(paths.Folders.Concat(paths.Spare), Is.Empty);
    }

    /// <summary>The index among the agents' files makes it a new one, and without any index it is no event.</summary>
    [Test]
    public void AnEvent_IsFoundByItsIndex()
    {
        Assert.That(EventPaths.Find(_folder), Is.Null);

        Directory.CreateDirectory(Path.Combine(_folder, "agents"));
        File.WriteAllText(Path.Combine(_folder, "agents", "what-it-saw.json"), "{}");

        Assert.That(EventPaths.Find(_folder), Is.EqualTo(EventPaths.OfNew(_folder)));
    }

    private string[] Relative(params string[] paths) =>
        [.. paths.Select(path => Path.GetRelativePath(_folder, path).Replace('\\', '/'))];
}
