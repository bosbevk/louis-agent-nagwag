using System.Text.Json;
using System.Text.Json.Serialization;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting.Noticed;

namespace Nagwag.Devices.Contract.Tests.Health.Reporting.Noticed;

/// <summary>How the newest event travels: four words, and none of them says that somebody is there.</summary>
public sealed class NoticedEventTests
{
    /// <summary>
    /// The id as its text, the time in UTC with a Z whatever offset it came with, the sensors by their wire names in
    /// their order, and whether it drives the Eye.
    /// </summary>
    [Test]
    public void ItTravels_AsAnIdATimeTheSensorsAndAYesOrNo()
    {
        var options = new JsonSerializerOptions(JsonSerializerOptions.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };
        var id = DeviceEventId.New();
        var elevenInPretoria = new DateTimeOffset(2026, 12, 7, 23, 0, 0, TimeSpan.FromHours(2));
        var noticed = new NoticedEvent(
            id, elevenInPretoria, [DevicePart.Radar, DevicePart.HeatSensor], IsDriving: true);

        var json = JsonSerializer.Serialize(noticed, options);

        const string rest = "\"noticedAtUtc\":\"2026-12-07T21:00:00Z\",\"noticedBy\":[\"radar\",\"heat_sensor\"]";
        Assert.That(json, Is.EqualTo($"{{\"eventId\":\"{id}\",{rest},\"isDriving\":true}}"));
    }
}
