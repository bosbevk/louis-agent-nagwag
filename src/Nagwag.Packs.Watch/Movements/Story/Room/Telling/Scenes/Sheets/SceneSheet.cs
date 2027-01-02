using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Sheets.Lines;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Sheets;

/// <summary>
/// A scene in words, which each form writes as it stands. The forms work nothing out, so they can't differ.
/// </summary>
/// <param name="Place">What the place is called; empty when nobody named it.</param>
/// <param name="Head">The time, the light and how many people, in one line.</param>
/// <param name="WhenEmpty">What stands in each part where nobody or nothing is listed.</param>
/// <param name="People">The people.</param>
/// <param name="Animals">The animals.</param>
/// <param name="Things">The things and vehicles.</param>
/// <param name="AlsoThere">Who is there and had no room, by id and certainty; empty for nobody.</param>
/// <param name="Happened">What happened.</param>
/// <param name="Moved">How each of them moved.</param>
/// <param name="NotTold">How much there was no room for; empty when all of it is told.</param>
/// <param name="News">Whom the person wasn't told of.</param>
/// <param name="NotKnown">What isn't known.</param>
/// <param name="Background">The drawing of the place.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record SceneSheet(string Place, string Head, EmptyWords WhenEmpty,
    IReadOnlyList<SheetEntry> People, IReadOnlyList<SheetEntry> Animals, IReadOnlyList<SheetEntry> Things,
    string AlsoThere, IReadOnlyList<SheetHappening> Happened, IReadOnlyList<SheetMove> Moved, string NotTold,
    string News, string NotKnown, SceneBackground Background);
