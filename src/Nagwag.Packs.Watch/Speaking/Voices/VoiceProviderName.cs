using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Speaking.Voices;

/// <summary>Who makes a voice's sound, as the settings name it.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0043-repeated-names-are-enums.md">the framework's ADR 0043: repeated names are enums</seealso>
public enum VoiceProviderName
{
    /// <summary>Microsoft's speech service, on the internet.</summary>
    [WireName("azure")] Azure,

    /// <summary>The Piper program, on this computer.</summary>
    [WireName("piper")] Piper,

    /// <summary>The pretend one, which gives a tone instead of words.</summary>
    [WireName("pretend")] Pretend
}
