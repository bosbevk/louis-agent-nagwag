using System.Xml.Linq;

namespace Nagwag.Rules.Tests.Projects.Packages;

/// <summary>
/// Reads the root's nuget.config for the feeds it may name: only its sources, their sign-in and their mapping, the
/// sources cleared and then exactly nuget and framework, each at its own address, the framework feed's sign-in read
/// from the environment, and the mapping cleared and then LouisAgent.* to framework and everything else to nuget.
/// NuGet hands a sign-in to a source by its key, never its address, and an address may be a folder, so both are fixed.
/// </summary>
public static class NuGetConfigCheck
{
    private const string Sources = "packageSources";
    private const string Credentials = "packageSourceCredentials";
    private const string Mapping = "packageSourceMapping";

    /// <summary>The entry that drops every source or mapping NuGet read before this file.</summary>
    private const string Clear = "clear";

    /// <summary>The entry that adds a feed, or a sign-in's value.</summary>
    private const string Add = "add";

    /// <summary>The framework feed's token, as the sign-in's entry reads in one line.</summary>
    private const string TokenEntry = $"{Add} key=ClearTextPassword value=%GITHUB_PACKAGES_TOKEN%";

    /// <summary>The framework feed's username, as the sign-in's entry reads in one line.</summary>
    private const string UsernameEntry = $"{Add} key=Username value=%GITHUB_PACKAGES_USERNAME%";

    /// <summary>The two feeds after the clear, each by its key, at the one address it may have.</summary>
    private static readonly Dictionary<string, string> Addresses = new(StringComparer.Ordinal)
    {
        ["framework"] = "https://nuget.pkg.github.com/bosbevk/index.json",
        ["nuget"] = "https://api.nuget.org/v3/index.json"
    };

    /// <summary>The only two attributes a feed's add may carry.</summary>
    private static readonly string[] FeedAttributes = ["key", "value"];

    /// <summary>The sources after the clear: each feed an add by its key, in any order.</summary>
    private static readonly string[] ExpectedSources =
        Addresses.Keys.Select(key => $"{Add} {key}").Order(StringComparer.Ordinal).ToArray();

    /// <summary>The sign-in: the framework feed alone, its username and its token each from the environment.</summary>
    private static readonly string[] ExpectedSignIn = [$"framework {TokenEntry} {UsernameEntry}"];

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

        foreach (string fault in FeedFaults(configuration))
            yield return $"{path}: {fault}";

        if (!HoldsTheSignIn(configuration))
            yield return $"{path}: {Credentials} is not framework's username and token from the environment";

        if (!HoldsAfterAClear(configuration, Mapping, ExpectedMapping))
            yield return $"{path}: {Mapping} is not <clear /> and then LouisAgent.* to framework and * to nuget";
    }

    /// <summary>Each of the two feeds that is at another address, or carries more than its key and address.</summary>
    private static IEnumerable<string> FeedFaults(XElement configuration)
    {
        var feeds = configuration.Elements(Sources).Elements(Add)
            .Where(feed => Addresses.ContainsKey((string?)feed.Attribute("key") ?? ""));

        foreach (var feed in feeds)
        {
            string key = (string)feed.Attribute("key")!;
            if (!string.Equals((string?)feed.Attribute("value"), Addresses[key], StringComparison.Ordinal))
                yield return $"the source {key} is not at {Addresses[key]}";

            foreach (var attribute in feed.Attributes().Where(attribute => !IsFeedAttribute(attribute)))
                yield return $"the source {key} holds {attribute.Name.LocalName} beside its key and value";
        }
    }

    /// <summary>The config holds one sign-in section, and in it only the framework feed's own two entries.</summary>
    private static bool HoldsTheSignIn(XElement configuration)
    {
        var sections = configuration.Elements(Credentials).ToList();

        return sections.Count == 1 && sections[0].Elements().Select(DescribeFully).SequenceEqual(ExpectedSignIn);
    }

    /// <summary>One of the two attributes a feed may carry, spelled exactly.</summary>
    private static bool IsFeedAttribute(XAttribute attribute) =>
        FeedAttributes.Contains(attribute.Name.LocalName, StringComparer.Ordinal);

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

    /// <summary>
    /// An entry in one line with every attribute as name=value, and its attributes and its own entries each in order,
    /// so nothing in it goes unseen and the order it was written in doesn't matter.
    /// </summary>
    private static string DescribeFully(XElement entry)
    {
        var attributes = entry.Attributes().Select(attribute => $"{attribute.Name.LocalName}={attribute.Value}");
        var children = entry.Elements().Select(DescribeFully);
        string[] parts =
        [
            entry.Name.LocalName,
            .. attributes.Order(StringComparer.Ordinal),
            .. children.Order(StringComparer.Ordinal)
        ];

        return string.Join(" ", parts);
    }
}
