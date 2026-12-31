namespace Nagwag.Bench.Cli.Telling.Drawing;

/// <summary>Who is there, as a person who read a text knows it. It decides whether "nobody" is news.</summary>
internal enum WhoIsThere
{
    /// <summary>The text says nothing of it.</summary>
    Unsaid,

    /// <summary>Nobody is there.</summary>
    Nobody,

    /// <summary>Somebody is, or may be, until a line says that they are gone.</summary>
    Somebody
}
