using Nagwag.Rules.Tests.Enums.CaughtCases;

namespace Nagwag.Rules.Tests.Enums;

/// <summary>
/// No src code turns one of Nagwag's own enums into text with ToString, since an enum's text is its .Wire(). The
/// caught cases, in this test assembly, prove each way the scan catches one and each it lets pass.
/// </summary>
public sealed class EnumToStringTests
{
    /// <summary>No compiled src assembly calls ToString on an enum one of them declares.</summary>
    [Test]
    public void NoSourceAssembly_CallsToStringOnAnEnumOfOurs()
    {
        var calls = EnumToStringScan.FindCalls(EnumToStringScan.FindSourceAssemblies());

        Assert.That(calls.Select(Describe), Is.Empty, "write the member's .Wire() instead");
    }

    /// <summary>A ToString on an enum boxed into an object is found, naming the enum.</summary>
    [Test]
    public void ABoxedToString_IsFound()
    {
        var calls = FindCaughtCalls(typeof(BoxedToString));

        Assert.That(calls.Select(Describe),
            Is.EqualTo(new[] { $"{typeof(BoxedToString).FullName}::NameOf ({typeof(Shade).FullName})" }));
    }

    /// <summary>A plain ToString on an enum, which the compiler writes as a constrained call, is found.</summary>
    [Test]
    public void AConstrainedToString_IsFound()
    {
        var calls = FindCaughtCalls(typeof(ConstrainedToString))
            .Where(call => call.Method.EndsWith("::NameOf", StringComparison.Ordinal));

        Assert.That(calls.Select(Describe),
            Is.EqualTo(new[] { $"{typeof(ConstrainedToString).FullName}::NameOf ({typeof(Shade).FullName})" }));
    }

    /// <summary>An enum joined to a string with a plus reaches the same constrained ToString, and is found.</summary>
    [Test]
    public void AnEnumConcatenatedIntoAString_IsFound()
    {
        var calls = FindCaughtCalls(typeof(ConstrainedToString))
            .Where(call => call.Method.EndsWith("::Labelled", StringComparison.Ordinal));

        Assert.That(calls.Select(Describe),
            Is.EqualTo(new[] { $"{typeof(ConstrainedToString).FullName}::Labelled ({typeof(Shade).FullName})" }));
    }

    /// <summary>A ToString on an enum declared in a generic type, named through a generic instance, is found.</summary>
    [Test]
    public void AConstrainedToStringInAGeneric_IsFound()
    {
        var generic = typeof(ConstrainedInAGeneric<>);
        string tint = $"{generic.FullName}+{nameof(ConstrainedInAGeneric<>.Tint)}";

        var calls = FindCaughtCalls(generic);

        Assert.That(calls.Select(Describe), Is.EqualTo(new[] { $"{generic.FullName}::NameOf ({tint})" }));
    }

    /// <summary>A ToString on .NET's own enum or on a number is not ours, and passes.</summary>
    [Test]
    public void AFrameworkEnumsToString_Passes()
    {
        var calls = FindCaughtCalls(typeof(FrameworkEnumToString));

        Assert.That(calls, Is.Empty);
    }

    /// <summary>A record's own text writes its enum for a person, and passes.</summary>
    [Test]
    public void ARecordsOwnText_Passes()
    {
        var calls = FindCaughtCalls(typeof(RecordWithAShade));

        Assert.That(calls, Is.Empty);
    }

    /// <summary>The calls the scan finds in this test assembly, in the methods of one caught case.</summary>
    private static List<EnumToStringScan.EnumToStringCall> FindCaughtCalls(Type caughtCase)
    {
        var calls = EnumToStringScan.FindCalls([typeof(EnumToStringTests).Assembly.Location]);

        return calls.Where(call => call.Method.StartsWith($"{caughtCase.FullName}::", StringComparison.Ordinal))
            .ToList();
    }

    /// <summary>A call as a reader finds it: the method, then the enum in brackets.</summary>
    private static string Describe(EnumToStringScan.EnumToStringCall call) => $"{call.Method} ({call.Enum})";
}
