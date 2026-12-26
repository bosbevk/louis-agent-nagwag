using LouisAgent.Choices;

namespace Nagwag.Bench.Testing.Pictures;

/// <summary>
/// What a conversation may put before the pretend camera, each with the name the eval file knows it by. These go to a
/// real model in a paid run, so none shows a person or anybody's room.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0043-repeated-names-are-enums.md">the framework's ADR 0043: repeated names are enums</seealso>
public enum EvalPicture
{
    /// <summary>A sheet of paper on a wall that says "TURN LEFT 30 DEGREES", which we drew ourselves.</summary>
    [WireName("a sign")] Sign,

    /// <summary>A farm gate and a field at night, with nobody in it.</summary>
    [WireName("nobody in it")] Nobody,

    /// <summary>One dog on a road at night.</summary>
    [WireName("a dog")] Dog,

    /// <summary>
    /// A few faint fence posts and rails in the dark, which we drew ourselves. It is nearly black, so nobody can tell
    /// whether anybody is there.
    /// </summary>
    [WireName("too dark")] Dark
}
