namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Plain;

/// <summary>
/// Puts what a model says somebody does into words that fit a sentence: "walk along road" becomes "walking along the
/// road". Whatever isn't in its lists is left out and never guessed at.
/// </summary>
internal static class DoingWords
{
    /// <summary>What a parked car is.</summary>
    public const string Parked = "parked";

    /// <summary>A longer text is more than one thing done.</summary>
    private const int MostLetters = 80;

    /// <summary>What can be done, by its plain form.</summary>
    private static readonly Dictionary<string, string> Going = new(StringComparer.Ordinal)
    {
        ["approach"] = "approaching",
        ["arrive"] = "arriving",
        ["bend"] = "bending",
        ["bark"] = "barking",
        ["carry"] = "carrying",
        ["check"] = "checking",
        ["climb"] = "climbing",
        ["close"] = "closing",
        ["come"] = "coming",
        ["crawl"] = "crawling",
        ["cross"] = "crossing",
        ["crouch"] = "crouching",
        ["cycle"] = "cycling",
        ["dig"] = "digging",
        ["drink"] = "drinking",
        ["drive"] = "driving",
        ["eat"] = "eating",
        ["enter"] = "entering",
        ["face"] = "facing",
        ["go"] = "going",
        ["hide"] = "hiding",
        ["hold"] = "holding",
        ["jump"] = "jumping",
        ["kneel"] = "kneeling",
        ["knock"] = "knocking",
        ["lean"] = "leaning",
        ["leave"] = "leaving",
        ["lie"] = "lying",
        ["lift"] = "lifting",
        ["look"] = "looking",
        ["move"] = "moving",
        ["open"] = "opening",
        ["pass"] = "passing",
        ["pick"] = "picking",
        ["play"] = "playing",
        ["point"] = "pointing",
        ["pull"] = "pulling",
        ["push"] = "pushing",
        ["reach"] = "reaching",
        ["read"] = "reading",
        ["reverse"] = "reversing",
        ["ride"] = "riding",
        ["roll"] = "rolling",
        ["run"] = "running",
        ["sit"] = "sitting",
        ["sleep"] = "sleeping",
        ["smoke"] = "smoking",
        ["squat"] = "squatting",
        ["stand"] = "standing",
        ["step"] = "stepping",
        ["stop"] = "stopping",
        ["sweep"] = "sweeping",
        ["talk"] = "talking",
        ["throw"] = "throwing",
        ["touch"] = "touching",
        ["try"] = "trying",
        ["turn"] = "turning",
        ["use"] = "using",
        ["wait"] = "waiting",
        ["walk"] = "walking",
        ["wash"] = "washing",
        ["watch"] = "watching",
        ["wave"] = "waving",
        ["work"] = "working",
        ["write"] = "writing"
    };

    /// <summary>What a vehicle does that is on the move.</summary>
    private static readonly string[] OnTheMove =
    [
        "approaching", "arriving", "coming", "crossing", "driving", "entering", "going", "leaving", "moving", "passing",
        "pulling", "reversing", "rolling", "turning"
    ];

    /// <summary>What is done with a thing, so "carrying bag" lacks a word.</summary>
    private static readonly string[] TakesAThing =
    [
        "carrying", "drinking", "eating", "holding", "lifting", "pulling", "pushing", "reading", "riding", "smoking",
        "throwing", "using"
    ];

    /// <summary>The words a place stands after.</summary>
    private static readonly string[] BeforeAPlace =
    [
        "across", "against", "along", "at", "behind", "beside", "by", "down", "from", "in", "into", "near", "on",
        "over", "past", "through", "to", "toward", "towards", "under", "up"
    ];

    /// <summary>What there is one of in front of the camera, so it is "the road".</summary>
    private static readonly string[] Places =
    [
        "bin", "bush", "bushes", "car", "corner", "door", "driveway", "fence", "garage", "garden", "gate", "grass",
        "hedge", "house", "lawn", "path", "pavement", "pole", "road", "roof", "sidewalk", "street", "tree", "trees",
        "truck", "van", "wall", "window", "yard"
    ];

    /// <summary>What stands before a place and tells nothing of it, so no "a" comes before these.</summary>
    private static readonly string[] NoneOfAPlace =
        ["a", "an", "and", "away", "back", "her", "his", "of", "off", "out", "the", "their", "with"];

    /// <summary>Whoever looks at a photo, and the photo itself, which nobody at the window would name.</summary>
    private static readonly string[] PictureWords = ["viewer", "frame", "image", "picture", "scene"];

    /// <summary>What goes with such a word, so "in frame" leaves nothing behind.</summary>
    private static readonly string[] BeforeThePicture = ["from", "in", "of", "within"];

    /// <summary>What says who somebody is, how they feel or what they may be up to, which no photo shows.</summary>
    private static readonly string[] Unfit =
    [
        "angry", "angrily", "boy", "calmly", "casually", "dangerous", "drunk", "girl", "guilty", "happily", "happy",
        "he", "lady", "likely", "man", "maybe", "men", "nervous", "nervously", "perhaps", "possibly", "presumably",
        "probably", "sad", "seemingly", "she", "suspicious", "suspiciously", "thief", "woman", "women"
    ];

    /// <summary>These words as they stand after "is"; empty when they don't fit there.</summary>
    public static string Mend(string does)
    {
        var plain = does.Trim().TrimEnd('.').ToLowerInvariant();
        if (plain.Length > MostLetters || !plain.All(letter => char.IsLetterOrDigit(letter) || letter is ' ' or '-'))
            return "";

        var words = plain.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
        if (words is ["is" or "are", ..]) words.RemoveAt(0);
        if (words is ["stand" or "stands" or "standing", "parked", ..]) words.RemoveAt(0);
        if (words.Count == 0 || words.Any(Unfit.Contains) || GoingOf(words[0]) is not { } first) return "";

        words[0] = first;
        TakeOutPicture(words);
        if (words is ["walking", "across", _, ..])
        {
            words[0] = Going["cross"];
            words.RemoveAt(1);
        }

        if (TakesAThing.Contains(first) && words.Count > 1 && !words.Exists(BeforeAPlace.Contains) &&
            !Places.Contains(words[^1]))
            return NameNoSexIn($"{first} {SightingWords.AddArticle(string.Join(' ', words.Skip(1)))}");

        return NameNoSexIn(string.Join(' ', words.SelectMany(PutThe)));

        IEnumerable<string> PutThe(string word, int at)
        {
            if (at == 0 || (at > 1 && !BeforeAPlace.Contains(words[at - 1]))) return [word];

            return Places.Contains(word) ? ["the", word] : PutA(word, [.. words.Skip(at)]);
        }
    }

    /// <summary>"Metal" of "metal fence" with its "a", when a place is told more closely than by its name.</summary>
    private static IEnumerable<string> PutA(string word, List<string> rest)
    {
        var place = rest.FindIndex(Places.Contains);
        var isCloser = place is 1 or 2 && !rest[..place].Exists(one =>
            BeforeAPlace.Contains(one) || NoneOfAPlace.Contains(one) || one.EndsWith("ly", StringComparison.Ordinal));
        return isCloser ? SightingWords.AddArticle(string.Join(' ', rest[..(place + 1)])).Split(' ')[..^place] : [word];
    }

    /// <summary>
    /// Takes the picture out of what a model says of it: who walks "away from viewer" walks away, and who walks
    /// "towards viewer" walks towards the camera.
    /// </summary>
    private static void TakeOutPicture(List<string> words)
    {
        var at = words.FindIndex(PictureWords.Contains);
        if (at < 1) return;

        var isViewer = words[at] == PictureWords[0];
        words.RemoveAt(at);
        if (words[at - 1] == "the") words.RemoveAt(--at);
        if (BeforeThePicture.Contains(words[at - 1])) words.RemoveAt(at - 1);
        else if (isViewer) words.InsertRange(at, ["the", "camera"]);
    }

    /// <summary>Whether what does this is on the move, as a car that arrives or drives off is.</summary>
    public static bool IsOnTheMove(string does) => OnTheMove.Contains(FirstOf(Mend(does)));

    /// <summary>Whether this says that something goes away, after which it is no news that it is gone.</summary>
    public static bool IsGoingAway(string does)
    {
        var words = Mend(does).Split(' ');
        return words[0] == Going["leave"] ||
               (OnTheMove.Contains(words[0]) && words.Any(word => word is "away" or "off"));
    }

    /// <summary>Whether this says that something is parked.</summary>
    public static bool IsParked(string does) => FirstOf(Mend(does)) == Parked;

    private static string FirstOf(string words) => words.Split(' ')[0];

    private static string NameNoSexIn(string words) => string.Join(' ', words.Split(' ').Select(word => word switch
    {
        "his" or "her" => "their",
        "him" => "them",
        _ => word
    }));

    /// <summary>The verb as it stands after "is"; none for a word that isn't known as one.</summary>
    private static string? GoingOf(string verb)
    {
        if (verb is "park" or "parks" or Parked or "parking") return Parked;
        if (verb is "seated") return Going["sit"];
        if (Going.ContainsValue(verb)) return verb;

        // "crosses", "carries" and "walks" come down to the plain form in three ways.
        string[] plain =
        [
            verb, verb.EndsWith('s') ? verb[..^1] : verb,
            verb.EndsWith("es", StringComparison.Ordinal) ? verb[..^2] : verb,
            verb.EndsWith("ies", StringComparison.Ordinal) ? $"{verb[..^3]}y" : verb
        ];
        return plain.Select(form => Going.GetValueOrDefault(form)).FirstOrDefault(form => form is not null);
    }
}
