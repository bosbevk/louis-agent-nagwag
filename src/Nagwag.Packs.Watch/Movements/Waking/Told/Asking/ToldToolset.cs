using LouisAgent.Abstractions.Packs;

namespace Nagwag.Packs.Watch.Movements.Waking.Told.Asking;

/// <summary>The toolset for what the watchman told, with the guide that goes with it.</summary>
internal static class ToldToolset
{
    /// <summary>The guide that tells an agent it is the watchman who told what stands in the chat.</summary>
    private const string Guide = "told-photos";

    /// <summary>The same guide where it can't look by itself, such as when no picture may go to a model.</summary>
    private const string GuideWithNoWatch = "told-photos-no-watch";

    /// <summary>The set under this name, empty where the AI is never woken.</summary>
    public static PackToolset Make(string name, bool wakes, bool watches, Func<IReadOnlyList<object>> makeTools) =>
        new(name, "Opens, or reads again, the photo of something the watchman told the person",
            Skill: (wakes, watches) switch
            {
                (false, _) => null,
                (_, true) => Guide,
                _ => GuideWithNoWatch
            }, MissingSettings: _ => [],
            CreateTools: _ => wakes ? makeTools() : [],
            ToolTypes: wakes ? [typeof(ToldPhotoTools), typeof(AskToldPhotoTools)] : []);
}
