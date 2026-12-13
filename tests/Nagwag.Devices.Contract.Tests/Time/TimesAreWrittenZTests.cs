using System.Reflection;
using System.Text.Json.Serialization;
using Nagwag.Devices.Contract.Time;

namespace Nagwag.Devices.Contract.Tests.Time;

/// <summary>
/// Every time the contract sends carries the converter that writes it with a Z, so none can slip out in another form.
/// </summary>
public sealed class TimesAreWrittenZTests
{
    /// <summary>Every public property of every public type in the contract.</summary>
    private static IEnumerable<PropertyInfo> PublicProperties() =>
        typeof(UtcTimeConverter).Assembly.GetExportedTypes()
            .SelectMany(type => type.GetProperties(BindingFlags.Public | BindingFlags.Instance));

    /// <summary>The property named as its type and its own name, so a failure says where to look.</summary>
    private static string Name(PropertyInfo property) => $"{property.DeclaringType!.Name}.{property.Name}";

    /// <summary>A time without the converter would go out with whatever offset it was made with.</summary>
    [Test]
    public void EveryDateTimeOffset_CarriesTheUtcTimeConverter()
    {
        var bare = PublicProperties()
            .Where(property => (Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType)
                               == typeof(DateTimeOffset))
            .Where(property => property.GetCustomAttribute<JsonConverterAttribute>()?.ConverterType
                               != typeof(UtcTimeConverter))
            .Select(Name)
            .ToList();

        Assert.That(bare, Is.Empty);
    }

    /// <summary>A DateTime has no place on the wire, so none may be in the contract.</summary>
    [Test]
    public void NoDateTime_IsInTheContract()
    {
        var found = PublicProperties()
            .Where(property => (Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType)
                               == typeof(DateTime))
            .Select(Name)
            .ToList();

        Assert.That(found, Is.Empty);
    }
}
