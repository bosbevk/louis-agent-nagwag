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
    /// Right after an offer the program opens its photo. Any other time it is a line for the AI, and while the Eye is
    /// away, when no line reaches it, the program opens the photo offered last.
    /// </summary>
    [WireName("show me")] ShowMe,

    /// <summary>Show me, in Afrikaans.</summary>
    [WireName("wys my")] WysMy,

    /// <summary>The same, but it opens a photo only right after the offer.</summary>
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
