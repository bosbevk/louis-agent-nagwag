using System.Globalization;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Storage.Closing;

namespace Nagwag.Bench.Cli.Photos.Keeping.Saving;

/// <summary>
/// Where each file of an event lies, for whoever writes, reads or clears one away. An event of before has all its
/// files together, and one of now has only what a person opens first at the top.
/// </summary>
/// <param name="Folder">The event's folder.</param>
/// <param name="IsOfBefore">Whether all its files lie together in it.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
internal sealed record EventPaths(string Folder, bool IsOfBefore)
{
    private const string Saving = ".saving";
    private const string Jpeg = ".jpg";

    /// <summary>The most photos an event of before could have.</summary>
    private const int MostBefore = 500;

    /// <summary>What happened, for the person to read.</summary>
    public string Story => Path.Combine(Folder, "story.txt");

    /// <summary>The drawing of the event for the person. No model ever gets it.</summary>
    public string ScenePicture => Path.Combine(Folder, "scene.svg");

    /// <summary>The folder of the files for the program and its agents, the index among them.</summary>
    public string Agents => In("agents");

    /// <summary>The index, which also says that the event is ours.</summary>
    public string Index => Path.Combine(Agents, KeptEvent.FileName);

    /// <summary>The scene after each look.</summary>
    public string Scenes => Path.Combine(Agents, "scene.json");

    /// <summary>The newest scene as a model may read it, with nothing of the background.</summary>
    public string SceneForModel => Path.Combine(Agents, "scene-for-model.svg");

    private string Photos => In("photos");

    private string Strips => In("strips");

    private string Boxed => In("with-boxes");

    /// <summary>The folders in it that are ours; none in an event of before.</summary>
    public IReadOnlyList<string> Folders => IsOfBefore ? [] : [Boxed, Strips, Photos, Agents];

    /// <summary>
    /// Those of them whose files the photos can do without, in the order they go when room is short; none in an event
    /// of before.
    /// </summary>
    public IReadOnlyList<string> Spare => IsOfBefore ? [] : [Boxed, Strips];

    /// <summary>Whether a photo can still be kept here, since nobody took away what it needs.</summary>
    public bool CanTakePhotos => Directory.Exists(Photos) && Directory.Exists(Agents);

    /// <summary>The paths of an event that begins now in this folder.</summary>
    public static EventPaths OfNew(string folder) => new(folder, IsOfBefore: false);

    /// <summary>
    /// The paths of the event that lies in this folder; none when no index of ours is there, or one of its folders is
    /// only a link to elsewhere.
    /// </summary>
    public static EventPaths? Find(string folder)
    {
        var (now, before) = (OfNew(folder), new EventPaths(folder, IsOfBefore: true));
        if (KeptEvent.LiesIn(now.Agents)) return now.Folders.Any(PrivateFolder.IsLink) ? null : now;

        return KeptEvent.LiesIn(before.Agents) ? before : null;
    }

    /// <summary>The photo with this number, from 1, as it was taken.</summary>
    public string Photo(int number) => Path.Combine(Photos, NameOf("photo", number));

    /// <summary>The copy of that photo with its boxes, for the person's eyes alone.</summary>
    public string WithBoxes(int number) => Path.Combine(Boxed, NameOf("photo", number));

    /// <summary>The film strip the Looking agent got, by the number of its newest photo.</summary>
    public string Strip(int number) => Path.Combine(Strips, NameOfStrip(number));

    /// <summary>What that strip is called.</summary>
    public static string NameOfStrip(int number) => NameOf("strip", number);

    /// <summary>Whether a file is named exactly as a whole photo or strip of ours is.</summary>
    public static bool IsPhotoOrStrip(string name) =>
        ReadNumber(name) is { } number && (name == NameOf("photo", number) || name == NameOfStrip(number));

    /// <summary>Where this file of the event is written first, so none has its name before it is whole.</summary>
    public string SavingOf(string file)
    {
        if (Path.GetDirectoryName(file) == Agents) return $"{file}{Saving}";

        // Two folders may have a file of the same name.
        var name = Path.GetRelativePath(Folder, file).Replace(Path.DirectorySeparatorChar, '-');
        return Path.Combine(Agents, $"{name}{Saving}");
    }

    /// <summary>
    /// The files in it with a name we give ourselves, half written ones too, but for the index. Whatever else lies
    /// there is the person's own.
    /// </summary>
    /// <param name="most">How many photos it has; none when its index can't say.</param>
    public IEnumerable<FileInfo> ListOurs(int? most)
    {
        var last = most ?? (IsOfBefore ? MostBefore : int.MaxValue);
        return Folders.Append(Folder).Where(Directory.Exists)
            .SelectMany(folder => new DirectoryInfo(folder).EnumerateFiles())
            .Where(file => IsOurs(file.FullName, last));
    }

    private bool IsOurs(string file, int last)
    {
        string[] scenes = [Scenes, SceneForModel, ScenePicture];
        IEnumerable<string> named = IsOfBefore ? scenes : [.. scenes, Story];
        if (ReadNumber(file) is { } number && number >= 1 && number <= last)
            named = named.Concat(IsOfBefore ? [Photo(number)] : [Photo(number), WithBoxes(number), Strip(number)]);
        return named.Any(one => file == one || file == SavingOf(one));
    }

    /// <summary>The number at the end of such a name as "photo-12.jpg"; none when it has none.</summary>
    private static int? ReadNumber(string file)
    {
        var name = Path.GetFileName(file.AsSpan());
        if (name.EndsWith(Saving, StringComparison.Ordinal)) name = name[..^Saving.Length];
        if (!name.EndsWith(Jpeg, StringComparison.Ordinal)) return null;

        var digits = name[(name.LastIndexOf('-') + 1)..^Jpeg.Length];
        return int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : null;
    }

    private string In(string folder) => IsOfBefore ? Folder : Path.Combine(Folder, folder);

    private static string NameOf(string what, int number) =>
        string.Create(CultureInfo.InvariantCulture, $"{what}-{number}{Jpeg}");
}
