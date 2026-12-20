namespace Nagwag.Rules.Tests.Agents;

/// <summary>
/// Reads the lists of agent names that the guards, the model hook, the routing table and the Codex pairing each keep,
/// so the roster test can set them side by side. A list that isn't found comes back empty.
/// </summary>
public static class AgentRoster
{
    /// <summary>The folder of the agents' own files.</summary>
    public const string AgentsFolder = ".claude/agents";

    /// <summary>The folder of Codex's pairing for each agent.</summary>
    public const string CodexFolder = ".codex/agents";

    /// <summary>The file that holds the Owners table.</summary>
    public const string OwnersFile = ".claude/skills/route-specialist-work/SKILL.md";

    private const string OwnersHeading = "## Owners";

    /// <summary>The names of the files in a folder with this ending, without it, in order.</summary>
    public static List<string> NamesIn(string root, string folder, string extension)
    {
        string path = Path.Combine(root, folder);
        if (!Directory.Exists(path)) return [];

        return Directory.EnumerateFiles(path, "*" + extension)
            .Select(file => Path.GetFileNameWithoutExtension(file))
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// The words inside the quotes of a shell variable's line, such as <c>judged="a b c"</c>, which may run over
    /// several lines. Empty when the file or the variable isn't there.
    /// </summary>
    public static List<string> ShellList(string root, string file, string variable)
    {
        string path = Path.Combine(root, file);
        if (!File.Exists(path)) return [];

        // A newline in front lets the first line of the file be found the same way as any other.
        string opening = "\n" + variable + "=\"";
        string text = "\n" + File.ReadAllText(path);
        int at = text.IndexOf(opening, StringComparison.Ordinal);
        if (at < 0) return [];

        int from = at + opening.Length;
        int end = text.IndexOf('"', from);
        if (end < 0) return [];

        return text[from..end].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).ToList();
    }

    /// <summary>The role named first in each row of the Owners table, in order. Empty when there is no table.</summary>
    public static List<string> OwnerRoles(string root)
    {
        string path = Path.Combine(root, OwnersFile);
        if (!File.Exists(path)) return [];

        return File.ReadAllLines(path)
            .SkipWhile(line => line.TrimEnd() != OwnersHeading)
            .Skip(1)
            .SkipWhile(line => !line.StartsWith('|'))
            .TakeWhile(line => line.StartsWith('|'))
            .Skip(2)
            .Select(row => row.Split('|')[2].Split(',')[0].Trim())
            .ToList();
    }
}
