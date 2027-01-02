using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.CloseUps.Holes;

namespace Nagwag.Packs.Watch.Messages.CloseUps;

/// <summary>
/// What a model is told of the close-ups that go along with a photo, and what it is asked of people beside their
/// count. Their words were measured as they stand, each text on one line.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum CloseUpMessage
{
    [Description("The whole photo:")]
    WholePhoto,

    [Description("""
        Close-up {Number}{FromPhoto}. A detector guesses '{Kind}', {Percent}% sure, {Across}% from the left, {Down}%
        from the top. It can be wrong:
        """)]
    [Holes(typeof(CloseUpHoles))]
    CloseUp,

    [Description(", from photo {Photo}")]
    [Holes(typeof(FromPhotoHoles))]
    FromPhoto,

    [Description("""
        A photo from a camera at a home, with close-ups of places in that same photo. The strip at the edge is the
        camera's own writing. First judge every close-up by itself, then the whole photo. Answer with JSON: seen is
        "clear", or "too dark" or "too blurred" when the photo hardly shows anything; closeups is a list with one word
        for each close-up, in order: "person", "animal", "thing" or "unclear"; what is at most 12 words on who or what
        is there; people is how many people are in the whole photo.
        """)]
    LookQuestion,

    [Description("""
        A photo from a camera at a home. The strip at the edge is the camera's own writing. Answer with JSON: seen is
        "clear", or "too dark" or "too blurred" when the photo hardly shows anything; what is at most 12 words on who or
        what is there; people is how many people are in the whole photo.
        """)]
    LookQuestionAlone,

    [Description("""
        Photos from a camera at a home, with close-ups of places in those same photos. The strip at the edge is the
        camera's own writing. First judge every close-up by itself, then the photos. Answer with JSON: closeups is a
        list with one word for each close-up, in order: "person", "animal", "thing" or "unclear"; what is at most 12
        words on who or what is there.
        """)]
    PacketQuestion,

    [Description("people is the most people in any one photo.")]
    PacketPeople,

    [Description("""
        somebody: whether any person can be seen: "yes", "no" or "cannot_tell".
        """)]
    Somebody
}
