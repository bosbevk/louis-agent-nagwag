using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Movements.Waking.Words;

/// <summary>
/// Why nobody can say what moved. It is decided by code and told in the program's own words, never the AI's.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum NoLook
{
    /// <summary>The person was busy in the chat for as long as a turn may wait.</summary>
    [WireName("person_busy")] PersonBusy,

    /// <summary>The Eye couldn't be reached, or its health couldn't be read.</summary>
    [WireName("eye_away")] EyeAway,

    /// <summary>Others had the camera for as long as the photo may take.</summary>
    [WireName("camera_busy")] CameraBusy,

    /// <summary>The Eye was asked for a photo and said no, which is also what a warm camera does.</summary>
    [WireName("refused")] Refused,

    /// <summary>The camera was asked, and no photo came.</summary>
    [WireName("no_photo")] NoPhoto,

    /// <summary>No picture may go to a model that could read it, so nobody looks at all.</summary>
    [WireName("cannot_look")] CannotLook,

    /// <summary>The photo came, and no reading of it did.</summary>
    [WireName("not_read")] NotRead,

    /// <summary>The photo was read, and what came back isn't the form that was asked for.</summary>
    [WireName("not_the_form")] AnswerNotTheForm,

    /// <summary>The photo was read, and the answer ran out of room before its end.</summary>
    [WireName("cut_short")] AnswerCutShort,

    /// <summary>The model that reads photos wouldn't read this one.</summary>
    [WireName("answer_refused")] AnswerRefused,

    /// <summary>The model that reads photos gave no answer in its time.</summary>
    [WireName("too_slow")] ReaderTooSlow,

    /// <summary>A look came to something again, after the person was told that one didn't.</summary>
    [WireName("sees_again")] SeesAgain,

    /// <summary>The AI failed, took too long or went over what one turn may use.</summary>
    [WireName("ai_failed")] AiFailed,

    /// <summary>The model's provider takes no request, with no credit left or its spending limit reached.</summary>
    [WireName("no_credit")] NoCredit,

    /// <summary>The provider takes requests again, after it had no credit or its limit was reached.</summary>
    [WireName("credit_back")] CreditBack
}
