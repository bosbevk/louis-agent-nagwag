using System.Xml.Linq;

namespace Nagwag.Rules.Tests.Projects.Packages;

/// <summary>
/// Reads the root's nuget.config for the feeds it may name: only its sources, their sign-in and their mapping, the
/// sources cleared and then exactly nuget and framework, the mapping cleared and then LouisAgent.* to framework and
/// everything else to nuget.
/// </summary>
public static class NuGetConfigCheck
{
    private const string Sources = "packageSources";
    private const string Credentials = "packageSourceCredentials";
    private const string Mapping = "packageSourceMapping";

    /// <summary>The entry that drops every source or mapping NuGet read before this file.</summary>
    private const string Clear = "clear";

    /// <summary>The two feeds after the clear, each an add by its key, in any order.</summary>
    private static readonly string[] ExpectedSources = ["add framework", "add nuget"];

    /// <summary>The mapping after the clear: each feed by its key, with the patterns it alone serves.</summary>
    private static readonly string[] ExpectedMapping =
        ["packageSource framework package LouisAgent.*", "packageSource nuget package *"];

    /// <summary>What is wrong with the config at this path from the root, each as its path and the fault.</summary>
    public static IEnumerable<string> ProblemsOf(string root, string path)
    {
        var configuration = XDocument.Load(Path.Combine(root, path)).Root!;

        foreach (var section in configuration.Elements().Where(IsOtherSection))
            yield return $"{path}: the section {section.Name.LocalName} is not allowed";

        if (!HoldsAfterAClear(configuration, Sources, ExpectedSources))
            yield return $"{path}: {Sources} is not <clear /> and then nuget and framework";

        if (!HoldsAfterAClear(configuration, Mapping, ExpectedMapping))
            yield return $"{path}: {Mapping} is not <clear /> and then LouisAgent.* to framework and * to nuget";
    }

    /// <summary>A section other than the sources, their sign-in and their mapping.</summary>
    private static bool IsOtherSection(XElement section) =>
        section.Name.LocalName is not (Sources or Credentials or Mapping);

    /// <summary>The config holds the section once, opening with a clear and then exactly these entries.</summary>
    private static bool HoldsAfterAClear(XElement configuration, string section, string[] expected)
    {
        var sections = configuration.Elements(section).ToList();
        var entries = sections.SelectMany(found => found.Elements()).Select(Describe).ToList();

        return sections.Count == 1 &&
               entries.FirstOrDefault() == Clear &&
               entries.Skip(1).Order(StringComparer.Ordinal).SequenceEqual(expected);
    }

    /// <summary>An entry in one line: its element's name, its key and pattern, then its own entries.</summary>
    private static string Describe(XElement entry)
    {
        string?[] own = [entry.Name.LocalName, (string?)entry.Attribute("key"), (string?)entry.Attribute("pattern")];

        return string.Join(" ", own.OfType<string>().Concat(entry.Elements().Select(Describe)));
    }
}
