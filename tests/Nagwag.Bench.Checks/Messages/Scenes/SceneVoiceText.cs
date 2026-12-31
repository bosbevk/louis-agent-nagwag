using System.ComponentModel;

namespace Nagwag.Bench.Checks.Messages.Scenes;

/// <summary>What the night watchman's instructions say in place of their parts on pictures and names.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum SceneVoiceText
{
    [Description("""
        1. The program looked for you, and its message holds the scene: who and what is there, what happened and what is
           new. Go by that at once, as "The scene" below says.
        """)]
    FirstStep,

    [Description("""
        The scene

        You never see a picture. The scene stands in its place, as text, as JSON or as a drawing in SVG. When you get
        more than one of these, they all say the same.

        - Who, where, when and how many are the program's own, and are facts.
        - What stands behind "Looks like" or "seems" comes from another model, which can be wrong. Say it as "seems" or
          "looks like".
        - "sure" means that somebody or something is there. "maybe" means that nobody knows if it is there at all.
          Always say "maybe" of a maybe, and never count it with the sure ones.
        - "not seen" and "not known" mean just that. Never fill them in, and never from somebody else in the scene.
        - Tell only of what NEW points at. The rest is there so that you understand it. When NEW says "nothing", end
          with `NothingNew`.
        """)]
    TheScene,

    [Description("""
        What you call people and things

        Everybody and everything in the scene has an id, such as P1 or B1.

        - Call each by that id, every time, just as it stands there. The program writes a name in its place.
        - Never make up an id or a name, and never change one.
        - Never say that somebody took or owns a thing. Say where it was seen and who holds one now.
        """)]
    WhatYouCallThem
}
