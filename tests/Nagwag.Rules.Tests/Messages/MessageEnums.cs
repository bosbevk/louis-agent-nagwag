using DescriptionAttribute = System.ComponentModel.DescriptionAttribute;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using LouisAgent.Abstractions.Logging;
using LouisAgent.Abstractions.Messages;
using Nagwag.Rules.Tests.Enums;

namespace Nagwag.Rules.Tests.Messages;

/// <summary>
/// Knows which enums of Nagwag's own code are messages, and finds the ones that look like messages but sit outside a
/// Messages folder.
/// </summary>
public static class MessageEnums
{
    /// <summary>The framework's types a message goes through: to name its holes, fill its template or log it.</summary>
    private static readonly string[] MessageTypes =
        [typeof(HolesAttribute).FullName!, typeof(MessageText).FullName!, typeof(MessageLogging).FullName!];

    /// <summary>The namespace segment a message enum's folder gives it.</summary>
    private const string MessagesSegment = "Messages";

    /// <summary>The endings that name an enum as a message or a text.</summary>
    private static readonly string[] Endings = ["Message", "Text"];

    /// <summary>The src assemblies this test project reads, loaded.</summary>
    public static IReadOnlyList<Assembly> LoadSourceAssemblies() =>
        EnumToStringScan.FindSourceAssemblies().Select(Assembly.LoadFrom).ToList();

    /// <summary>Whether the assembly uses the framework's messages, so it is expected to hold message enums.</summary>
    public static bool UsesMessages(string assemblyPath)
    {
        using var file = new PEReader(File.OpenRead(assemblyPath));
        var metadata = file.GetMetadataReader();
        return metadata.TypeReferences.Select(metadata.GetTypeReference)
            .Select(type => $"{metadata.GetString(type.Namespace)}.{metadata.GetString(type.Name)}")
            .Any(MessageTypes.Contains);
    }

    /// <summary>The enums among these types that sit in a namespace with Messages as one of its segments.</summary>
    public static IReadOnlyList<Type> Pick(IEnumerable<Type> types) =>
        types.Where(type => type.IsEnum && IsInMessagesNamespace(type)).ToList();

    /// <summary>The enums outside a Messages namespace that carry a [Description] or are named for a message.</summary>
    public static IReadOnlyList<string> FindStrays(IEnumerable<Type> types) =>
        types.Where(type => type.IsEnum && !IsInMessagesNamespace(type))
            .Where(type => HasDescribedMember(type) || IsNamedForText(type))
            .Select(type => type.FullName!)
            .ToList();

    /// <summary>Whether one segment of the type's namespace is Messages.</summary>
    private static bool IsInMessagesNamespace(Type type) =>
        type.Namespace?.Split('.').Contains(MessagesSegment) ?? false;

    /// <summary>Whether any member of the enum carries a [Description], which is what a message's text is.</summary>
    private static bool HasDescribedMember(Type type) =>
        type.GetFields(BindingFlags.Public | BindingFlags.Static)
            .Any(field => field.GetCustomAttribute<DescriptionAttribute>() is not null);

    /// <summary>Whether the enum's name ends the way a message or a text enum's does.</summary>
    private static bool IsNamedForText(Type type) =>
        Endings.Any(ending => type.Name.EndsWith(ending, StringComparison.Ordinal));
}
