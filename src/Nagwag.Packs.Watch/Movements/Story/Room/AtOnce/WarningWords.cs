namespace Nagwag.Packs.Watch.Movements.Story.Room.AtOnce;

/// <summary>
/// The words by which the program knows a warning in what a model said of somebody. In doubt they are one, so the
/// person rather hears of a hammer too many.
/// </summary>
internal static class WarningWords
{
    /// <summary>How many words may stand between going and "over", as in "gets one leg over".</summary>
    private const int MostBeforeOver = 3;

    // What stands on one line between slashes is one thing in other words, and goes by the first of them.
    private static readonly Entry[] Weapons = EntriesOf(
        "knife/knives/blade/dagger", "machete/panga", "sword", "spear/assegai", "axe/hatchet", "pickaxe/pick axe",
        "gun/handgun/pistol/revolver/firearm", "rifle/shotgun/ak 47/ak47", "weapon", "baton/bat/knobkerrie", "sjambok",
        "crossbow", "crowbar/crow bar/pry bar/iron bar/metal bar/steel bar", "tyre iron/tire iron",
        "bolt cutter/boltcutter/cutter", "pipe/iron pipe/metal pipe/steel pipe", "rod/iron rod/metal rod/steel rod",
        "hammer/sledgehammer", "screwdriver", "chisel", "wrench/spanner", "pliers", "grinder", "lock pick");

    private static readonly IReadOnlySet<string> WeaponWords = Weapons.SelectMany(one => one.Stems).ToHashSet();

    private static readonly Entry[] WaysIn = EntriesOf(
        "gate", "door", "window", "lock/padlock/latch", "garage", "car/vehicle/bakkie/truck/van", "bars/chain");

    private static readonly Entry[] Walls = EntriesOf("wall", "fence", "gate", "palisade", "railing");

    private static readonly IReadOnlySet<string> Tries = StemsOf(
        "try tries test tug shake shook rattle force break broke bang smash pry pries fiddle tamper");

    /// <summary>What is done to a gate, and to a pram or a ball as well.</summary>
    private static readonly IReadOnlySet<string> Moves = StemsOf("pull push kick hit lift open handle");

    /// <summary>What is a try only with both of its words.</summary>
    private static readonly Entry[] TriesOfTwo = EntriesOf("pick lock", "cut lock", "cut padlock", "cut chain",
        "cut bars", "bend bars", "climb window", "crawl window", "reach through", "reach over");

    /// <summary>What anybody pushes, pulls or kicks about near a gate.</summary>
    private static readonly IReadOnlySet<string> Harmless = StemsOf("""
        pram stroller pushchair buggy wheelchair trolley cart wagon barrow wheelbarrow suitcase luggage bag box crate
        parcel bin ball bike bicycle motorbike scooter skateboard mower lawnmower broom hose child dog lead leash toy
        phone umbrella puddle
        """);

    private static readonly IReadOnlySet<string> Climbs = StemsOf("climb clamber scale atop");

    /// <summary>What is climbing only where a wall is named too.</summary>
    private static readonly IReadOnlySet<string> Jumps = StemsOf("jump vault crawl straddle");

    private static readonly IReadOnlySet<string> Hops = StemsOf("hop scramble");

    /// <summary>What is climbing only with "over" soon after it and a wall.</summary>
    private static readonly IReadOnlySet<string> Goes = StemsOf("go goes going went get got step lift leg swing");

    /// <summary>What anybody may climb, and a window, which is a way in and no wall.</summary>
    private static readonly IReadOnlySet<string> Steps = StemsOf(
        "stair staircase step ladder tree car vehicle bakkie truck van window puddle");

    private static readonly IReadOnlySet<string> Noes = WordsOf("no not without nor isnt cannot cant");

    /// <summary>What may stand between "no" and the thing that isn't there.</summary>
    private static readonly IReadOnlySet<string> AfterNo = WordsOf("a an any the see sign of visible or nor");

    /// <summary>What makes a gun a tool for the house.</summary>
    private static readonly IReadOnlySet<string> HouseGuns = WordsOf("glue spray caulking");

    private static readonly IReadOnlySet<string> Articles = WordsOf("a an the his her its their this that up");

    /// <summary>What makes "over" the way to a place, as in "goes over to the gate".</summary>
    private static readonly IReadOnlySet<string> Towards = WordsOf("to near by towards there at beside");

    /// <summary>What these name that looks like a weapon or a tool to break in with; none for "no weapon".</summary>
    public static IReadOnlyList<string> FindWeapons(string words)
    {
        var said = new SaidWords(words);
        List<string> found = [];
        for (var at = 0; at < said.Count; at++)
        {
            if (Noes.Contains(said.RawAt(at))) at = PassWhatIsNot(said, at);
            else if (!HouseGuns.Contains(said.RawAt(at - 1)) || said.StemAt(at) != "gun")
                found.AddRange(Weapons.Where(one => one.IsAt(said, at)).Select(one => one.Name));
        }

        return [.. found.Distinct()];
    }

    /// <summary>Which gate, door or car these say that somebody tries to open or move; none when they don't.</summary>
    public static IReadOnlyList<string> FindWaysTried(string words)
    {
        var said = new SaidWords(words);
        var there = StemsIn(said);
        var ways = NamesOf(WaysIn, there);
        return ways.Count > 0 && (NamesOf(TriesOfTwo, there).Count > 0 || SaysATry(said) ||
                                  said.PlacesOf(Moves).Any(at => IsOfAWayIn(said, at)))
            ? ways
            : [];
    }

    /// <summary>
    /// Which wall or fence these say that somebody climbs, by an empty name when they name none. None when they don't,
    /// or only say that somebody climbs the stairs or gets into a car.
    /// </summary>
    public static IReadOnlyList<string> FindClimbed(string words)
    {
        var said = new SaidWords(words);
        var there = StemsIn(said);
        var climbs = Climbs.Overlaps(there) || GoesOver(said, Hops);
        var walls = NamesOf(Walls, there);
        if (walls.Count == 0) return climbs && !Steps.Overlaps(there) ? [""] : [];

        return climbs || Jumps.Overlaps(there) || GoesOver(said, Goes) || IsUpAWall(said, there) ? walls : [];
    }

    /// <summary>Whether one is on top of it or pulls themselves up, and not a pram or a car up to it.</summary>
    private static bool IsUpAWall(SaidWords said, HashSet<string> there) =>
        said.PlacesOf(StemsOf("top")).Any(at => said.RawAt(at + 1) == "of") ||
        (there.IsSupersetOf(StemsOf("pull up")) && !there.Overlaps(Harmless) && !there.Overlaps(Steps));

    /// <summary>The place of the last word said not to be there, or of the "no" when that is of no weapon.</summary>
    private static int PassWhatIsNot(SaidWords said, int at)
    {
        var last = at;
        for (var next = at + 1; next < said.Count; next++)
        {
            // "Not visible" is no word of what follows it, and "no visible weapon" is.
            var isBetween = AfterNo.Contains(said.RawAt(next)) &&
                            (said.RawAt(next) != "visible" || said.RawAt(next - 1) != "not");
            if (WeaponWords.Contains(said.StemAt(next))) last = next;
            else if (!isBetween) break;
        }

        return last;
    }

    /// <summary>Whether one tries anything but to push a pram, say, which goes by the pushing.</summary>
    private static bool SaysATry(SaidWords said) => said.PlacesOf(Tries)
        .Any(at => said.RawAt(at + 1) != "to" || !Moves.Contains(said.StemAt(at + 2)));

    /// <summary>Whether this push or pull may be of the way in, and not of a pram on its way past.</summary>
    private static bool IsOfAWayIn(SaidWords said, int at)
    {
        // "The open gate" and "the gate is open" only say how it stands.
        if (said.RawAt(at) is "open" && said.RawAt(at - 1) is not "to" && !Articles.Contains(said.RawAt(at + 1)))
            return false;

        var moved = Enumerable.Range(at + 1, said.Count - at - 1).Select(said.StemAt)
            .TakeWhile(word => !Moves.Contains(word) && !WaysIn.Any(way => way.Stems.Contains(word))).ToHashSet();
        return moved.Contains("against") || !moved.Overlaps(Harmless);
    }

    private static bool GoesOver(SaidWords said, IReadOnlySet<string> verbs) => said.PlacesOf(verbs).Any(at =>
        Enumerable.Range(at + 1, MostBeforeOver)
            .Any(next => said.RawAt(next) == "over" && !Towards.Contains(said.RawAt(next + 1))));

    private static HashSet<string> StemsIn(SaidWords said) =>
        [.. Enumerable.Range(0, said.Count).Select(said.StemAt)];

    /// <summary>The names of those whose every word is there, each once.</summary>
    private static IReadOnlyList<string> NamesOf(Entry[] ones, IReadOnlySet<string> there) =>
        [.. ones.Where(one => one.Stems.All(there.Contains)).Select(one => one.Name).Distinct()];

    private static Entry[] EntriesOf(params string[] lines) =>
    [
        .. from line in lines
           let ways = line.Split('/')
           from way in ways
           select new Entry(ways[0], [.. StemsOf(way)])
    ];

    private static IReadOnlySet<string> StemsOf(string words) => WordsOf(words).Select(SaidWords.StemOf).ToHashSet();

    private static IReadOnlySet<string> WordsOf(string words) =>
        words.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).ToHashSet();

    /// <summary>One way to say a thing, and the name that thing goes by.</summary>
    private sealed record Entry(string Name, string[] Stems)
    {
        /// <summary>Whether its words stand here in their order: who "picks the lock" has no lock pick.</summary>
        public bool IsAt(SaidWords said, int at) =>
            Stems.Index().All(stem => said.StemAt(at + stem.Index) == stem.Item);
    }
}
