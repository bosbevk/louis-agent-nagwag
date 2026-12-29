using System.ComponentModel;
using LouisAgent.Choices;

namespace Nagwag.Bench.Cli.Starting.Spotting;

/// <summary>How much of each photo the spotter goes through, beside the whole view at once.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
[TypeConverter(typeof(SettingChoiceConverter<SpotterPieces>))]
public enum SpotterPieces
{
    /// <summary>All of its pieces, but one in turn while photos come faster than one a second.</summary>
    [WireName("by_pace")]
    ByPace,

    /// <summary>All of its pieces, whatever that takes.</summary>
    [WireName("always_all")]
    AlwaysAll
}
