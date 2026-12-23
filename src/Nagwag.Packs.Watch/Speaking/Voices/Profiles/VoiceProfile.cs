namespace Nagwag.Packs.Watch.Speaking.Voices.Profiles;

/// <summary>
/// One voice a person can choose: its short name, who makes it, the provider's own name for it, the language it
/// speaks, which speaker in a voice that holds several, and the voice that speaks when this one can't.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record VoiceProfile(
    string Name,
    VoiceProviderName Provider,
    string Voice,
    SpokenLanguage Language,
    int? Speaker,
    VoiceProfile? StandIn);
