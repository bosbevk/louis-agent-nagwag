namespace Nagwag.Bench.Cli.Spotting.Failures;

/// <summary>Why a request to the spotter got no answer.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum SpotterAskFailure
{
    /// <summary>It came in a turn that isn't the spotter's own.</summary>
    AnotherAgent,

    /// <summary>It isn't just the number of one photo, written as the spotter's own agent writes it.</summary>
    NotAPhotosNumber,

    /// <summary>The photo of that number isn't at hand, or was given already.</summary>
    NoSuchPhoto,

    /// <summary>Another photo is still at hand, and there is room for one.</summary>
    HandFull,

    /// <summary>A recorded run is going on, which could play back what was found on another photo.</summary>
    InsideATrial,

    /// <summary>The spotter itself said that it couldn't look, or answered for another photo.</summary>
    NotSpotted
}
