using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Messages.WarmthTool;
using Nagwag.Packs.Watch.Messages.WarmthTool.Holes;

namespace Nagwag.Packs.Watch.Warmth;

/// <summary>What the AI hears of how warm an Eye is: our own sentences, never a word the Eye wrote.</summary>
internal static class WarmthWords
{
    /// <summary>What this read of an Eye's health says of its warmth, or that nobody can say.</summary>
    public static string Tell(HealthRead read)
    {
        if (read.Health is not { Warmth: var warmth }) return MessageText.Format(WarmthToolMessage.NoAnswer);

        // Found by its name: an Eye may tell of more thermometers, in any order. The contract sees to it that this one
        // is there, once.
        var chip = warmth.Temperatures.Single(one => one.Of == Thermometer.PiChip);
        return chip is { Celsius.Value: { } celsius, ReadAtUtc: { } readAt }
            ? TellNumber(celsius, warmth.AnsweredAtUtc - readAt)
            : MessageText.Format(WarmthToolMessage.PiUnreadable);
    }

    /// <summary>The chip's number with its age, and that nothing judges it.</summary>
    private static string TellNumber(double celsius, TimeSpan age)
    {
        // Both are cut, never rounded up: 69.9 mustn't read as 70. And both are whole numbers, which every computer
        // writes the same.
        var seconds = new AgeInSecondsHoles((long)age.TotalSeconds);
        var number = new PiReadHoles((int)Math.Floor(celsius),
            MessageText.Format(WarmthToolMessage.AgeInSeconds, seconds));
        var told = MessageText.Format(WarmthToolMessage.PiRead, number);
        return $"{told}\n{MessageText.Format(WarmthToolMessage.NotJudged)}";
    }
}
