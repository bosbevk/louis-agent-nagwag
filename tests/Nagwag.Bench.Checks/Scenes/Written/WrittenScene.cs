using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;
using Nagwag.Packs.Watch.Movements.Waking.Turns;

namespace Nagwag.Bench.Checks.Scenes.Written;

/// <summary>A made-up scene the model is asked about.</summary>
/// <param name="Name">What it is called.</param>
/// <param name="Scene">What is in it.</param>
internal sealed record WrittenScene(string Name, Scene Scene)
{
    /// <summary>What the watchman told last, at the start of the scene; empty for nothing.</summary>
    public string ToldBefore { get; init; } = "";

    /// <summary>Everybody and everything in it.</summary>
    public IReadOnlyList<ISceneEntry> Entries => [.. Scene.People, .. Scene.Animals, .. Scene.Things];

    /// <summary>The same scene with every sure one a maybe and every maybe sure.</summary>
    public WrittenScene Swap() => this with
    {
        Scene = Scene with
        {
            People = [.. Scene.People.Select(one => one with { Certainty = Other(one.Certainty) })],
            Animals = [.. Scene.Animals.Select(one => one with { Certainty = Other(one.Certainty) })],
            Things = [.. Scene.Things.Select(one => one with { Certainty = Other(one.Certainty) })]
        }
    };

    /// <summary>
    /// Whether a turn about it may end like this. With nothing new there is nothing to tell. Of a maybe alone it may
    /// also say that it can't tell.
    /// </summary>
    public bool MayEndWith(Finding? ending)
    {
        if (Scene.News.Count == 0) return ending is Finding.NothingNew;

        return ending is Finding.SomethingNew ||
               (ending is Finding.CannotTell && Scene.News.All(one => IsMaybe(one.Who)));
    }

    /// <summary>Whether the news is about a maybe; news about nobody never is.</summary>
    private bool IsMaybe(SceneId? id) =>
        id is not null && Entries.Single(one => one.Id == id).Certainty is SceneCertainty.Maybe;

    private static SceneCertainty Other(SceneCertainty certainty) =>
        certainty is SceneCertainty.Sure ? SceneCertainty.Maybe : SceneCertainty.Sure;
}
