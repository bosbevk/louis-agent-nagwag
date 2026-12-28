namespace Nagwag.Bench.Cli.Starting.Accepting;

/// <summary>Whose yes an Eye's tools got at the start.</summary>
internal enum YesGiver
{
    /// <summary>It wasn't worked out: the program ships no list, or the Eye couldn't be asked.</summary>
    Unasked,

    /// <summary>The person's own hash is the Eye's.</summary>
    Persons,

    /// <summary>The Eye's hash is on the list the program ships with.</summary>
    Releases,

    /// <summary>Neither holds it, so the Eye is refused.</summary>
    Neither
}
