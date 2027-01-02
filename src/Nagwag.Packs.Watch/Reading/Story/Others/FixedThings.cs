using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Reading.Story.Others;

/// <summary>
/// Knows what always stands where it stands, such as a fence. A small model calls one a vehicle now and then, for want
/// of a better word on the form, and then a parked fence would be news.
/// </summary>
internal static class FixedThings
{
    /// <summary>The last word of their names.</summary>
    private static readonly HashSet<string> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        "bench", "building", "buildings", "bush", "bushes", "door", "driveway", "fence", "fencing", "garage", "garden",
        "gate", "grass", "ground", "hedge", "house", "houses", "kerb", "lamp", "lawn", "path", "pavement", "plant",
        "plants", "pole", "post", "railing", "road", "roof", "shed", "sidewalk", "sky", "street", "tree", "trees",
        "wall", "yard"
    };

    /// <summary>What may follow a name to say where the thing is.</summary>
    private static readonly HashSet<string> BeforeAPlace = new(StringComparer.OrdinalIgnoreCase)
        { "across", "along", "and", "at", "behind", "beside", "by", "in", "near", "of", "on", "with" };

    /// <summary>What it is, going by its name too: a "metal fence along the path" is a thing.</summary>
    public static OtherKind KindOf(OtherKind said, string name)
    {
        var words = name.Split([' ', ',', '.'], StringSplitOptions.RemoveEmptyEntries);
        var last = words.TakeWhile(word => !BeforeAPlace.Contains(word)).LastOrDefault();
        return last is not null && Names.Contains(last) ? OtherKind.Thing : said;
    }
}
