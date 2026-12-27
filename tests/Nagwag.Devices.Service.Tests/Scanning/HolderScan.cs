using System.Reflection;
using Microsoft.Extensions.Logging;

namespace Nagwag.Devices.Service.Tests.Scanning;

/// <summary>
/// Finds which types of an assembly hold one of some others: as a field, as a constructor's parameter, or by being one
/// themselves. What a lambda or an async method keeps counts as the type it is written in.
/// </summary>
internal static class HolderScan
{
    private const BindingFlags Declared = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic |
                                          BindingFlags.Instance | BindingFlags.Static;

    /// <summary>The outermost types of the assembly that hold one of these, each once.</summary>
    public static IReadOnlyList<Type> HoldersOf(Assembly assembly, IReadOnlyCollection<Type> held) =>
        assembly.GetTypes().Where(type => Holds(type, held)).Select(OutermostOf).Distinct().ToList();

    /// <summary>Whether this type keeps one of these, is made with one, or is one itself.</summary>
    private static bool Holds(Type type, IReadOnlyCollection<Type> held) =>
        type.GetFields(Declared).Any(field => Gives(field.FieldType, held)) ||
        type.GetConstructors(Declared).SelectMany(made => made.GetParameters())
            .Any(parameter => Gives(parameter.ParameterType, held)) ||
        held.Any(one => one != type && one.IsAssignableFrom(type));

    /// <summary>
    /// Whether one of these can be had from this type: it is one, or a list, a function or another generic type of one.
    /// </summary>
    private static bool Gives(Type type, IReadOnlyCollection<Type> held)
    {
        if (held.Any(one => one.IsAssignableFrom(type)))
            return true;
        if (type.HasElementType)
            return Gives(type.GetElementType()!, held);

        // A logger only carries the name of what it logs for.
        bool isLogger = type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ILogger<>);
        return !isLogger && type.GetGenericArguments().Any(argument => Gives(argument, held));
    }

    /// <summary>The type a nested one is written in, all the way out.</summary>
    private static Type OutermostOf(Type type)
    {
        while (type.DeclaringType is not null)
            type = type.DeclaringType;

        return type;
    }
}
