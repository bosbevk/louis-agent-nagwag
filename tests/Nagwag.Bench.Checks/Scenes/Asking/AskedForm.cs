using LouisAgent.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms;

namespace Nagwag.Bench.Checks.Scenes.Asking;

/// <summary>In which form, or in which forms one under the other, a written scene goes to the model.</summary>
public sealed record AskedForm
{
    private AskedForm(string name, params IReadOnlyList<SceneForm> parts) => (Name, Parts) = (name, parts);

    /// <summary>As plain text.</summary>
    public static AskedForm Text { get; } = new(SceneForm.Text.Wire(), SceneForm.Text);

    /// <summary>As JSON.</summary>
    public static AskedForm Json { get; } = new(SceneForm.Json.Wire(), SceneForm.Json);

    /// <summary>As a drawing.</summary>
    public static AskedForm Svg { get; } = new(SceneForm.Svg.Wire(), SceneForm.Svg);

    /// <summary>In all three.</summary>
    public static AskedForm All { get; } = new("all", SceneForm.Text, SceneForm.Json, SceneForm.Svg);

    /// <summary>Each of them alone.</summary>
    public static IReadOnlyList<AskedForm> Alone { get; } = [Text, Json, Svg];

    /// <summary>Any two of them, in both orders.</summary>
    public static IReadOnlyList<AskedForm> Pairs { get; } =
    [
        .. from first in Enum.GetValues<SceneForm>()
        from second in Enum.GetValues<SceneForm>()
        where first != second
        select new AskedForm($"{first.Wire()}+{second.Wire()}", first, second)
    ];

    /// <summary>What it is called, such as "json+svg", where the JSON stands first.</summary>
    public string Name { get; }

    /// <summary>What it is made of, in that order.</summary>
    internal IReadOnlyList<SceneForm> Parts { get; }
}
