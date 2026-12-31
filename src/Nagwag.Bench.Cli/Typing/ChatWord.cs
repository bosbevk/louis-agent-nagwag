using LouisAgent.Choices;

namespace Nagwag.Bench.Cli.Typing;

/// <summary>A word that means something to the program itself when a person types it alone.</summary>
internal enum ChatWord
{
    /// <summary>The chat ends, whatever the Eye does.</summary>
    [WireName("exit")] Exit,

    /// <summary>No line and no photo comes by itself.</summary>
    [WireName("quiet")] Quiet,

    /// <summary>They come again.</summary>
    [WireName("listen")] Listen,

    /// <summary>
    /// The program opens the photo it just offered, and with no such offer the newest there is, whether or not it
    /// shows anybody.
    /// </summary>
    [WireName("show me")] ShowMe,

    /// <summary>Show me, in Afrikaans.</summary>
    [WireName("wys my")] WysMy,

    /// <summary>The same.</summary>
    [WireName("show it")] ShowIt,

    /// <summary>The same, in Afrikaans.</summary>
    [WireName("wys dit")] WysDit,

    /// <summary>The same.</summary>
    [WireName("show the photo")] ShowThePhoto,

    /// <summary>The same.</summary>
    [WireName("open it")] OpenIt,

    /// <summary>The same.</summary>
    [WireName("open the photo")] OpenThePhoto,

    /// <summary>
    /// The program opens the newest photo it told of with somebody in it. With none, it is a line for the AI.
    /// </summary>
    [WireName("show the person")] ShowThePerson,

    /// <summary>The same.</summary>
    [WireName("show him")] ShowHim,

    /// <summary>The same.</summary>
    [WireName("show her")] ShowHer,

    /// <summary>The same.</summary>
    [WireName("show them")] ShowThem,

    /// <summary>It opens a photo only right after the offer. Any other time it is a line for the AI.</summary>
    [WireName("yes")] Yes,

    /// <summary>Yes, in Afrikaans.</summary>
    [WireName("ja")] Ja,

    /// <summary>Yes, the way people say it.</summary>
    [WireName("yeah")] Yeah,

    /// <summary>The same.</summary>
    [WireName("yep")] Yep,

    /// <summary>The same.</summary>
    [WireName("yup")] Yup,

    /// <summary>The same.</summary>
    [WireName("sure")] Sure,

    /// <summary>The same, politely.</summary>
    [WireName("yes please")] YesPlease,

    /// <summary>Yes, as many South Africans say it.</summary>
    [WireName("yebo")] Yebo
}
