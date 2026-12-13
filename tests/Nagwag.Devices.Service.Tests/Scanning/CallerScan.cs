using System.Reflection;
using System.Reflection.Emit;

namespace Nagwag.Devices.Service.Tests.Scanning;

/// <summary>
/// Finds which types of an assembly call a method, from every method's own instructions. A lambda or an async
/// method counts as the type it is written in.
/// </summary>
internal static class CallerScan
{
    private const BindingFlags Declared = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic |
                                          BindingFlags.Instance | BindingFlags.Static;

    /// <summary>The outermost types of the assembly whose methods name this one, each once.</summary>
    public static IReadOnlyList<Type> CallersOf(Assembly assembly, MethodBase target) =>
        assembly.GetTypes()
            .SelectMany(type => type.GetMethods(Declared).Cast<MethodBase>().Concat(type.GetConstructors(Declared)))
            .Where(method => Names(method, target))
            .Select(method => OutermostOf(method.DeclaringType!))
            .Distinct()
            .ToList();

    /// <summary>
    /// Whether any instruction of the method's body names the target, as a call or as a method's address.
    /// </summary>
    private static bool Names(MethodBase method, MethodBase target)
    {
        var body = method.GetMethodBody()?.GetILAsByteArray();
        if (body is null)
            return false;

        var position = 0;
        while (position < body.Length)
        {
            var code = InstructionReader.CodeAt(body, ref position);
            if (code.OperandType == OperandType.InlineMethod &&
                IsTarget(method, BitConverter.ToInt32(body, position), target))
                return true;

            position += InstructionReader.OperandSize(code, body, position);
        }

        return false;
    }

    /// <summary>Whether this token, read in the method's own generic context, is the target method.</summary>
    private static bool IsTarget(MethodBase method, int token, MethodBase target)
    {
        var typeArguments = method.DeclaringType!.IsGenericType ? method.DeclaringType.GetGenericArguments() : null;
        var methodArguments = method.IsGenericMethod ? method.GetGenericArguments() : null;
        var named = method.Module.ResolveMethod(token, typeArguments, methodArguments);
        return named is not null && named.Module == target.Module && named.MetadataToken == target.MetadataToken;
    }

    /// <summary>
    /// The type a nested one is written in, all the way out, so what the compiler made counts as its own.
    /// </summary>
    private static Type OutermostOf(Type type)
    {
        while (type.DeclaringType is not null)
            type = type.DeclaringType;

        return type;
    }
}
