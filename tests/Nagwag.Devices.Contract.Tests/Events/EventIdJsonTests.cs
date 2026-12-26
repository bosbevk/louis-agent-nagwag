using System.Text.Json;
using Nagwag.Devices.Contract.Events;

namespace Nagwag.Devices.Contract.Tests.Events;

/// <summary>
/// An event's id travels as its Guid's text, and nothing else is read as one: an id that names no event is refused, in
/// both directions.
/// </summary>
public sealed class EventIdJsonTests
{
    /// <summary>What is written is the id's own text, and it is read back as the same id.</summary>
    [Test]
    public void AnId_TravelsAsItsText_AndComesBackTheSame()
    {
        var id = DeviceEventId.New();

        var json = JsonSerializer.Serialize(id, JsonSerializerOptions.Web);

        Assert.Multiple(() =>
        {
            Assert.That(json, Is.EqualTo($"\"{id}\""));
            Assert.That(JsonSerializer.Deserialize<DeviceEventId>(json, JsonSerializerOptions.Web), Is.EqualTo(id));
        });
    }

    /// <summary>What isn't an id the camera could have made is refused, never read as some id.</summary>
    [TestCase("\"00000000-0000-0000-0000-000000000000\"", TestName = "Refused_TheEmptyId")]
    [TestCase("\"3f2b8c1e5d474a909e1b6c0d2f7a8b34\"", TestName = "Refused_AnIdWithoutItsDashes")]
    [TestCase("\"the last one\"", TestName = "Refused_Words")]
    [TestCase("\"\"", TestName = "Refused_NoText")]
    [TestCase("null", TestName = "Refused_Null")]
    [TestCase("7", TestName = "Refused_ANumber")]
    [TestCase("{}", TestName = "Refused_AnObject")]
    public void WhatIsNoId_IsRefused(string json) =>
        Assert.That(() => JsonSerializer.Deserialize<DeviceEventId>(json, JsonSerializerOptions.Web),
            Throws.InstanceOf<JsonException>());

    /// <summary>A default id, which C# can always make, names no event, so it is never sent as one.</summary>
    [Test]
    public void ADefaultId_IsNeverWritten() =>
        Assert.That(() => JsonSerializer.Serialize(default(DeviceEventId), JsonSerializerOptions.Web),
            Throws.InstanceOf<JsonException>());
}
