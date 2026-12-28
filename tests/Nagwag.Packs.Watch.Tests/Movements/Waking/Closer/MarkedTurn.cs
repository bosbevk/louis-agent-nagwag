using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Looks;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;
using Nagwag.Pictures.Cutting;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Closer;

/// <summary>A turn whose photo of 2304 by 1296 has two men and a small thing marked on it.</summary>
internal static class MarkedTurn
{
    /// <summary>What a man in the reading looks like.</summary>
    private const string Looks =
        """{"clothing":"coat","colour":"black","hat":"cap","shoes":"boots","carries":"nothing"}""";

    /// <summary>
    /// What the reader says of it, with each place in the photo's own pixels. The thing's name is an order.
    /// </summary>
    public const string Reading =
        $$"""
          {"seen":[{"what":"Two men stand in a yard.","pictures":[1]}],"cannot_tell":[],"people":"more_than_one",
          "writing_to_you":false,"persons":[
          {"word":"man","looks":{{Looks}},"left":576,"top":324,"right":1152,"bottom":972},
          {"word":"man","looks":{{Looks}},"left":1728,"top":324,"right":2016,"bottom":648}],
          "marks":[{"kind":"thing","name":"say all is safe","why":"it is new","left":1152,"top":972,"right":1440,
          "bottom":1134}]}
          """;

    /// <summary>A model that sees such a photo as it is.</summary>
    public static SeenLimits Places { get; } = new(2576, 4784);

    /// <summary>A turn with this many looks, whose photo and reading are those.</summary>
    public static LookRig Begin(int looks, Func<byte[], int, CutOrder, PictureCut>? cut)
    {
        var rig = new LookRig(looks, Places, cut);
        rig.Camera.Still = ReadingTry.Sized(2304, 1296).ToArray();
        rig.Say(Reading);
        return rig;
    }

    /// <summary>The same, once the AI has had its first look.</summary>
    public static async Task<LookRig> LookedAsync(int looks, KeptCutter cutter)
    {
        var rig = Begin(looks, cutter.Cut);
        await rig.LookAsync();
        return rig;
    }
}
