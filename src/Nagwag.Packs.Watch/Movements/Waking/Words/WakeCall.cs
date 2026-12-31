using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Naming;
using Nagwag.Packs.Watch.Noticing;

namespace Nagwag.Packs.Watch.Movements.Waking.Words;

/// <summary>All that the AI is told when it is woken.</summary>
/// <param name="Moved">Every movement since it was last told of any, the oldest first.</param>
/// <param name="Lost">The sensors known to be broken or silent now, which may have missed something.</param>
/// <param name="IsNewVisit">Whether this is the first time it is woken for this visit.</param>
/// <param name="CanLook">Whether it has a tool to look with.</param>
/// <param name="Before">What it last told the person in this chat; none when it told nothing yet.</param>
/// <param name="LastFailed">Whether its last turn came to nothing, which the person was told then.</param>
public sealed record WakeCall(IReadOnlyList<Moved> Moved, NoticingSensors Lost, bool IsNewVisit, bool CanLook,
    ToldBefore? Before, bool LastFailed)
{
    /// <summary>
    /// What a look the program began came to, with any other model's words in a frame; none when the AI looks itself.
    /// The scene is at its end, so whoever writes the message puts this last.
    /// </summary>
    public string? Looked { get; init; }

    /// <summary>What everybody in that scene is called; none without one.</summary>
    internal SceneNames Names { get; init; } = SceneNames.None;

    /// <summary>What the person read, with the ids of the scene for the names it has.</summary>
    public string NameByIds(string words) => Names.WriteIds(words);
}
