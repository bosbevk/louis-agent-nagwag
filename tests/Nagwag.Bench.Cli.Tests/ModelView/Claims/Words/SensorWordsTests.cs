using Nagwag.Bench.Cli.ModelView.Claims.Words;

namespace Nagwag.Bench.Cli.Tests.ModelView.Claims.Words;

/// <summary>The sensors in the program's own words, each only as far as it gave a reading.</summary>
public sealed class SensorWordsTests
{
    [TestCase("""{"radar":{"detected":true,"metres":4.5},"heat":{"detected":true}}""",
        "The radar notices movement 4.5 metres away. The heat sensor notices warmth.")]
    [TestCase("""{"radar":{"detected":false,"metres":0},"heat":{"detected":true}}""",
        "The heat sensor notices warmth.")]
    [TestCase("""{"radar":{"detected":false,"metres":0},"heat":{"detected":false}}""",
        "Neither sensor notices anything right now.")]
    [TestCase("""{"radar":null,"heat":{"detected":false}}""",
        "I can't read the sensors now, so I can't say if anybody is there.")]
    public void WhatTheyNotice_IsTold(string answer, string told) =>
        Assert.That(SensorWords.Tell(answer), Is.EqualTo(told));
}
