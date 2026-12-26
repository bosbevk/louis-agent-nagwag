using System.Globalization;
using System.Reflection;
using Microsoft.Extensions.Configuration;

namespace Nagwag.Rules.Tests.Programs;

/// <summary>
/// Reads each program's appsettings.json beside the options types its assembly holds, found by their Section
/// constant. It finds a setting the file leaves out, a key no setting takes, a value off its default, a section no
/// type owns, and a BindConfiguration that names no type's Section.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public static class AppSettingsScan
{
    /// <summary>The file a program's settings start from, opened by name, so a developer's own is never read.</summary>
    private const string SettingsFile = "appsettings.json";

    /// <summary>The section .NET's own logging reads, which no options type of ours owns.</summary>
    private const string LoggingSection = "Logging";

    /// <summary>The constant an options type names its section with.</summary>
    private const string SectionConstant = "Section";

    /// <summary>The call that binds an options type to its section, up to its first argument.</summary>
    private const string BindCall = "BindConfiguration(";

    /// <summary>Each fault in the programs' appsettings.json files, as a line saying what is wrong.</summary>
    public static List<string> FindProblems(string root) =>
        ProgramNames.FromHosts(root)
            .Where(program => File.Exists(SettingsPath(root, program)))
            .SelectMany(program => FindProblems(root, program))
            .ToList();

    /// <summary>The keys the program's appsettings.json gives a value, as Device:Area; none without the file.</summary>
    public static List<string> NamedKeys(string root, string program)
    {
        string file = SettingsPath(root, program);
        return File.Exists(file) ? NamedKeysIn(Read(file)) : [];
    }

    /// <summary>The program's options types, or none when its assembly can't be loaded.</summary>
    public static List<Type>? OptionsTypesOf(string program)
    {
        Assembly assembly;
        try
        {
            assembly = Assembly.Load(program);
        }
        catch (IOException)
        {
            // Not found, or found and not loadable: either way its options can't be read.
            return null;
        }

        return assembly.GetTypes()
            .Where(type => SectionOf(type) is not null)
            .OrderBy(type => type.FullName, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>One program's faults: a program whose options can't be read is one fault, never skipped.</summary>
    private static List<string> FindProblems(string root, string program)
    {
        var types = OptionsTypesOf(program);
        if (types is null)
            return [$"{program}: {SettingsFile} is there, but Nagwag.Rules.Tests can't load {program}'s assembly"];

        var settings = Read(SettingsPath(root, program));
        return types.SelectMany(type => FindSectionProblems(program, settings, type))
            .Concat(FindUnownedSections(program, settings, types))
            .Concat(FindBindings(root, program, types))
            .ToList();
    }

    /// <summary>
    /// The keys of one type's section against its settings, both ways, then its values against the type's own.
    /// </summary>
    private static IEnumerable<string> FindSectionProblems(string program, IConfiguration settings, Type type)
    {
        var section = settings.GetSection(SectionOf(type)!);
        var walked = Walk(type, section.Path).ToList();
        var named = NamedKeysIn(section);

        var missing = walked.Except(named, StringComparer.OrdinalIgnoreCase)
            .Select(key => $"{program}: {key} is a setting {SettingsFile} doesn't name");
        var stray = named.Except(walked, StringComparer.OrdinalIgnoreCase)
            .Select(key => $"{program}: {SettingsFile} names {key}, which no setting takes")
            .ToList();

        // A key no setting takes is named above, so the binder's refusal of the same key isn't named again.
        var values = stray.Count == 0 ? FindValuesOffDefault(program, section, type) : [];
        return missing.Concat(stray).Concat(values);
    }

    /// <summary>
    /// Binds the section into a new options object, refusing a key it has no property for, and names each setting
    /// whose value isn't the one the type starts with.
    /// </summary>
    private static IEnumerable<string> FindValuesOffDefault(string program, IConfigurationSection section, Type type)
    {
        object defaults = Activator.CreateInstance(type)!;
        object bound;
        try
        {
            bound = section.Get(type, binder => binder.ErrorOnUnknownConfiguration = true) ?? defaults;
        }
        catch (InvalidOperationException refused)
        {
            return [$"{program}: {SettingsFile}'s {section.Path} doesn't bind: {refused.Message}"];
        }

        return SettableProperties(type)
            .Select(property => (property.Name, Set: property.GetValue(bound), Default: property.GetValue(defaults)))
            .Where(setting => !Equals(setting.Set, setting.Default))
            .Select(setting => OffItsDefault(program, $"{section.Path}:{setting.Name}", setting.Set, setting.Default));
    }

    /// <summary>A setting off its default, both values written the same way on every machine.</summary>
    private static string OffItsDefault(string program, string key, object? set, object? start) =>
        string.Create(CultureInfo.InvariantCulture,
            $"{program}: {SettingsFile} sets {key} to {set}, not its default {start}");

    /// <summary>Each top-level section of the file that is no options type's and isn't .NET's logging.</summary>
    private static IEnumerable<string> FindUnownedSections(string program, IConfiguration settings, List<Type> types)
    {
        var owned = types.Select(type => SectionOf(type)!.Split(':')[0])
            .Append(LoggingSection)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return settings.GetChildren()
            .Where(section => !owned.Contains(section.Key))
            .Select(section =>
                $"{program}: {SettingsFile}'s section {section.Key} is no options type's, nor {LoggingSection}");
    }

    /// <summary>Each BindConfiguration in the program's code that names no options type's Section.</summary>
    private static IEnumerable<string> FindBindings(string root, string program, List<Type> types)
    {
        var named = types.Select(type => $"{type.Name}.{SectionConstant}").ToHashSet(StringComparer.Ordinal);
        string folder = Path.Combine(root, RepositoryFiles.SourceFolder, program);
        return RepositoryFiles.EnumerateFiles(folder, "*.cs")
            .Select(file => RepositoryFiles.PathFromRoot(root, file))
            .Order(StringComparer.Ordinal)
            .SelectMany(path => FindBindings(program, path, File.ReadAllText(Path.Combine(root, path)), named));
    }

    /// <summary>
    /// One file's bindings: a type's Section by its name, as ControllerOptions.Section, or a bare Section in a file
    /// that declares one, as an options type binding itself.
    /// </summary>
    private static IEnumerable<string> FindBindings(string program, string path, string text, HashSet<string> named)
    {
        bool declaresASection = text.Contains($"const string {SectionConstant} =", StringComparison.Ordinal);
        for (int at = text.IndexOf(BindCall, StringComparison.Ordinal);
             at >= 0;
             at = text.IndexOf(BindCall, at + BindCall.Length, StringComparison.Ordinal))
        {
            string argument = FirstArgument(text, at + BindCall.Length);
            string lastTwo = string.Join('.', argument.Split('.').TakeLast(2));
            if (named.Contains(lastTwo) || (declaresASection && argument == SectionConstant)) continue;

            int line = text.AsSpan(0, at).Count('\n') + 1;
            yield return $"{program}: {path}:{line} binds {argument}, which is no options type's {SectionConstant}";
        }
    }

    /// <summary>A call's first argument, from where it starts to its first comma or closing bracket.</summary>
    private static string FirstArgument(string text, int start)
    {
        int end = text.IndexOfAny([',', ')'], start);
        return (end < 0 ? text[start..] : text[start..end]).Trim();
    }

    /// <summary>
    /// The key paths a type's settings fill, as Section:Property, going into a property that holds settings of its
    /// own, as Camera:Pan:MinDegrees.
    /// </summary>
    private static IEnumerable<string> Walk(Type type, string path) =>
        SettableProperties(type).SelectMany(property => IsOptionsObject(property.PropertyType)
            ? Walk(property.PropertyType, $"{path}:{property.Name}")
            : [$"{path}:{property.Name}"]);

    /// <summary>The properties the binder can fill: public, with a public setter, init counting.</summary>
    private static IEnumerable<PropertyInfo> SettableProperties(Type type) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.GetIndexParameters().Length == 0 && property.SetMethod is { IsPublic: true });

    /// <summary>A class of settings the binder fills: a parameterless constructor, not text or an address.</summary>
    private static bool IsOptionsObject(Type type) =>
        type.IsClass && type != typeof(string) && type != typeof(Uri) &&
        type.GetConstructor(Type.EmptyTypes) is not null;

    /// <summary>The section an options type names in its Section constant, or none for any other type.</summary>
    private static string? SectionOf(Type type) =>
        type.GetField(SectionConstant, BindingFlags.Public | BindingFlags.Static) is { IsLiteral: true } field &&
        field.FieldType == typeof(string)
            ? (string?)field.GetRawConstantValue()
            : null;

    /// <summary>
    /// The keys below this point that hold a value, each by its full path. A key holding "" is named; one holding null
    /// or {} isn't counted, so the file must give each setting a value.
    /// </summary>
    private static List<string> NamedKeysIn(IConfiguration settings) =>
        settings.AsEnumerable()
            .Where(entry => entry.Value is not null)
            .Select(entry => entry.Key)
            .ToList();

    /// <summary>The program's appsettings.json, read through .NET's own JSON configuration reader.</summary>
    private static IConfigurationRoot Read(string file)
    {
        using var stream = File.OpenRead(file);
        return new ConfigurationBuilder().AddJsonStream(stream).Build();
    }

    /// <summary>Where a program's appsettings.json sits.</summary>
    private static string SettingsPath(string root, string program) =>
        Path.Combine(root, RepositoryFiles.SourceFolder, program, SettingsFile);
}
