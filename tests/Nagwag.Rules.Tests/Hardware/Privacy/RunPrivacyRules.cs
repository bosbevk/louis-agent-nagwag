using System.Buffers.Binary;
using System.IO.Compression;

namespace Nagwag.Rules.Tests.Hardware.Privacy;

/// <summary>Walks every bench run's files, so no private number or secret reaches the repository.</summary>
internal static class RunPrivacyRules
{
    private const string Gzip = ".gz";

    private static readonly string[] Pictures = [".jpg", ".png"];

    /// <summary>The files of every hardware/*/bench/ folder whose lines are read: all but the pictures.</summary>
    public static IEnumerable<string> FilesRead(string root) => BenchFiles(root).Where(file => !IsPicture(file));

    /// <summary>Where a run holds what it must not, by path, line and kind, never by the text.</summary>
    public static List<string> Find(string root) =>
        BenchFiles(root).SelectMany(file => CheckFile(root, file))
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToList();

    /// <summary>Every file of every hardware/*/bench/ folder, pictures too.</summary>
    private static IEnumerable<string> BenchFiles(string root)
    {
        string hardware = Path.Combine(root, "hardware");
        if (!Directory.Exists(hardware)) return [];

        return Directory.EnumerateDirectories(hardware)
            .Select(device => Path.Combine(device, "bench"))
            .Where(Directory.Exists)
            .SelectMany(bench => RepositoryFiles.EnumerateFiles(bench, "*"));
    }

    /// <summary>A picture's bytes are chance, so only its name is judged.</summary>
    private static bool IsPicture(string file) =>
        Pictures.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase);

    /// <summary>What one file's name and lines hold.</summary>
    private static IEnumerable<string> CheckFile(string root, string file)
    {
        string at = RepositoryFiles.PathFromRoot(root, file);

        // A private name ends the check, since any further finding would print the path that holds it.
        string? named = RunPrivacyNames.FindPrivateName(at);
        if (named is not null) yield return named;
        if (named is not null) yield break;

        if (RunPrivacyNames.IsNamedForASecret(file)) yield return $"{at}: a file's name";
        if (IsPicture(file)) yield break;

        List<string>? lines = ReadLines(file);
        if (lines is null) yield return $"{at}: a .gz that won't open";
        if (lines is null) yield break;

        foreach (var (line, number) in lines.Select((line, index) => (line, index + 1)))
            foreach (string kind in RunPrivacyLines.FindKinds(line))
                yield return $"{at}:{number}: {kind}";
    }

    /// <summary>The file's lines, a .gz opened and UTF-16 known by its mark. None if it won't open whole.</summary>
    private static List<string>? ReadLines(string file)
    {
        byte[] bytes = File.ReadAllBytes(file);
        if (file.EndsWith(Gzip, StringComparison.OrdinalIgnoreCase))
        {
            byte[]? opened = Open(bytes);
            if (opened is null) return null;
            bytes = opened;
        }

        using var reader = new StreamReader(new MemoryStream(bytes));
        var lines = new List<string>();
        while (reader.ReadLine() is { } line) lines.Add(line);
        return lines;
    }

    /// <summary>What a .gz holds, or none when it is no gzip or was cut off.</summary>
    private static byte[]? Open(byte[] packed)
    {
        if (packed.Length < sizeof(uint)) return null;

        var opened = new MemoryStream();
        try
        {
            using var gzip = new GZipStream(new MemoryStream(packed), CompressionMode.Decompress);
            gzip.CopyTo(opened);
        }
        catch (InvalidDataException)
        {
            return null;
        }

        // .NET ends a cut-off file without an error. A whole one ends with the length of what it holds.
        uint said = BinaryPrimitives.ReadUInt32LittleEndian(packed.AsSpan(packed.Length - sizeof(uint)));
        return said == (uint)opened.Length ? opened.ToArray() : null;
    }
}
