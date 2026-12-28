using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Ranges;
using Nagwag.Devices.Service.Messages.Settings.Ranges;
using Nagwag.Devices.Service.Messages.Settings.Ranges.Holes;

namespace Nagwag.Devices.Service.Settings.Ranges;

/// <summary>The words that refuse a setting outside its range, and the start's answer made of them.</summary>
internal static class RangeRefusal
{
    /// <summary>The words that refuse the key's value and never repeat it, or none when the range allows it.</summary>
    public static string? Find<T>(string key, T value, AllowedRange<T> range)
        where T : IComparable<T>
    {
        if (range.Allows(value))
            return null;

        if (range.IsOneValue)
        {
            var only = new SettingNotItsOnlyValueHoles(key, range.Least);
            return MessageText.Format(RangeMessage.SettingNotItsOnlyValue, only);
        }

        var outside = new SettingOutsideRangeHoles(key, range.Least, range.Most);
        return MessageText.Format(RangeMessage.SettingOutsideRange, outside);
    }

    /// <summary>Passes when nothing was refused, else fails with every refusal.</summary>
    public static ValidateOptionsResult ResultOf(params string?[] found)
    {
        var refusals = found.OfType<string>().ToList();
        return refusals.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(refusals);
    }
}
