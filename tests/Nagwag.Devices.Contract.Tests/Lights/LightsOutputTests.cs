using System.Text.Json;
using System.Text.Json.Serialization;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Lights;

namespace Nagwag.Devices.Contract.Tests.Lights;

/// <summary>The lights' output travels by two names, one each, in the tool's arguments and replies.</summary>
public sealed class LightsOutputTests
{
    private static readonly JsonSerializerOptions Options = new() { Converters = { new JsonStringEnumConverter() } };

    /// <summary>Off is "off" and on is "on".</summary>
    [Test]
    public void TheTwoOutputs_EachHaveTheirWireName() =>
        Assert.That(Enum.GetValues<LightsOutput>().Select(output => output.Wire()), Is.EqualTo(new[] { "off", "on" }));

    /// <summary>The names JSON writes for the two outputs are the wire names.</summary>
    [Test]
    public void TheTwoOutputs_AreWrittenAsTheirWireNames() =>
        Assert.Multiple(() =>
        {
            Assert.That(JsonSerializer.Serialize(LightsOutput.Off, Options), Is.EqualTo("\"off\""));
            Assert.That(JsonSerializer.Serialize(LightsOutput.On, Options), Is.EqualTo("\"on\""));
        });

    /// <summary>The wire name "on" reads back as on.</summary>
    [Test]
    public void TheWireNameOn_ReadsBackAsOn() =>
        Assert.That(JsonSerializer.Deserialize<LightsOutput>("\"on\"", Options), Is.EqualTo(LightsOutput.On));
}
