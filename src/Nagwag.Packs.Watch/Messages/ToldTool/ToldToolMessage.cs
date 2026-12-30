using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.ToldTool.Holes;

namespace Nagwag.Packs.Watch.Messages.ToldTool;

/// <summary>
/// What the AI reads once it asked for the photo of something it told. Our own words come first, and what was told
/// follows inside a frame.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum ToldToolMessage
{
    [Description(
        "The photo was handed to the person's screen. Whether they have seen it isn't known. It is the photo of what " +
        "you told them:\n{Framed}")]
    [Holes(typeof(FramedHoles))]
    Shown,

    [Description("Nobody on it has a box, so say that you couldn't point at them on the photo.")]
    NobodyMarked,

    [Description("It has no box round anybody, so say that you couldn't point at anybody on the photo. That never " +
                 "means that nobody is there.")]
    NoBox,

    [Description(
        "Not everything you told of has a box on it, so say that you couldn't point at everything on the photo.")]
    SomethingUnmarked,

    [Description(
        "No photo was opened. It couldn't be opened on this computer. Don't take a new one in its place. What you " +
        "told:\n{Framed}")]
    [Holes(typeof(FramedHoles))]
    NotOpened,

    [Description(
        "No photo was opened. The photo of number {Number} can't be opened. Don't take a new one in its place. What " +
        "you told:\n{Framed}\nThe numbers whose photo can be opened: {List}")]
    [Holes(typeof(GoneHoles))]
    Gone,

    [Description("none")]
    None,

    [Description(
        "No photo was opened. You told nothing with the number {Number}. The numbers there are, with their times: " +
        "{List}")]
    [Holes(typeof(NoSuchHoles))]
    NoSuchNumber,

    [Description("No photo was opened. You told nothing yet in this chat, so there is no photo of it.")]
    NothingTold,

    [Description("{Number} ({At})")]
    [Holes(typeof(ListedHoles))]
    Listed,

    [Description("{At}  {Sentence}")]
    [Holes(typeof(WhatWasToldHoles))]
    WhatWasTold,

    [Description("{Read}\nThey read only that. All that you saw:\n{InFull}")]
    [Holes(typeof(InFullHoles))]
    InFull,

    [Description(
        "You opened that photo for this message already, so it wasn't opened again. It is the photo of what you told " +
        "them:\n{Framed}")]
    [Holes(typeof(FramedHoles))]
    OpenAlready
}
