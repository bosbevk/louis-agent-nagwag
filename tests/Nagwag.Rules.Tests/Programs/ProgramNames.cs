using System.Text;

namespace Nagwag.Rules.Tests.Programs;

/// <summary>
/// Reads the programs' names from the two rules files that list them: the paths in hosts.md's header, braces
/// opened out, and the backticked names in repo-map.md's sentence about the five.
/// </summary>
public static class ProgramNames
{
    /// <summary>The words that start repo-map.md's sentence naming the programs.</summary>
    public const string Marker = "Five of the projects are programs that start on a machine:";

    private const string RulesFolder = ".claude/rules";
    private const string SourcePrefix = $"{RepositoryFiles.SourceFolder}/";

    /// <summary>The folders under src/ that hosts.md's header loads for, by name.</summary>
    public static List<string> FromHosts(string root)
    {
        string file = Path.Combine(root, RulesFolder, "hosts.md");
        string? line = File.Exists(file)
            ? File.ReadLines(file).FirstOrDefault(found => found.StartsWith("paths:", StringComparison.Ordinal))
            : null;
        int open = line?.IndexOf('[') ?? -1;
        int close = line?.LastIndexOf(']') ?? -1;
        if (line is null || open < 0 || close < open) return [];

        return SplitOutsideBraces(line[(open + 1)..close])
            .Select(path => path.Trim().Trim('"'))
            .SelectMany(ExpandBraces)
            .Where(path => path.StartsWith(SourcePrefix, StringComparison.Ordinal))
            .Select(path => path[SourcePrefix.Length..].Split('/')[0])
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>The names repo-map.md's sentence puts in backticks, or null when the sentence is gone.</summary>
    public static List<string>? FromRepoMap(string root)
    {
        string file = Path.Combine(root, RulesFolder, "repo-map.md");
        if (!File.Exists(file)) return null;

        // The sentence runs over lines, so the text is read as one, and it ends at the first full stop and space.
        string text = string.Join(' ', File.ReadAllLines(file));
        int at = text.IndexOf(Marker, StringComparison.Ordinal);
        if (at < 0) return null;

        string sentence = text[(at + Marker.Length)..];
        int end = sentence.IndexOf(". ", StringComparison.Ordinal);
        if (end >= 0) sentence = sentence[..end];

        return sentence.Split('`')
            .Where((_, index) => index % 2 == 1)
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>Opens each brace group, as <c>a/{b,c}/d</c> into <c>a/b/d</c> and <c>a/c/d</c>.</summary>
    private static IEnumerable<string> ExpandBraces(string path)
    {
        int open = path.IndexOf('{');
        int close = open < 0 ? -1 : path.IndexOf('}', open);
        if (close < 0) return [path];

        string head = path[..open];
        string tail = path[(close + 1)..];
        return path[(open + 1)..close].Split(',').SelectMany(option => ExpandBraces($"{head}{option}{tail}"));
    }

    /// <summary>Splits a list at its commas, leaving the commas inside braces alone.</summary>
    private static List<string> SplitOutsideBraces(string list)
    {
        List<string> parts = [];
        var part = new StringBuilder();
        int depth = 0;
        foreach (char letter in list)
        {
            if (letter == '{') depth++;
            if (letter == '}') depth--;
            if (letter == ',' && depth == 0)
            {
                parts.Add(part.ToString());
                part.Clear();
                continue;
            }

            part.Append(letter);
        }

        parts.Add(part.ToString());
        return parts;
    }
}
