using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Scene.Holes;

namespace Nagwag.Packs.Watch.Messages.Scene;

/// <summary>The words on the picture of an event, which only the person gets.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum PictureMessage
{
    [Description("{Day}, {Times}")]
    [Holes(typeof(PictureTitleHoles))]
    Title,

    [Description("{From} to {Until}")]
    [Holes(typeof(FromUntilHoles))]
    FromUntil
}
