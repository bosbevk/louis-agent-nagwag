namespace Nagwag.Bench.Checks.Messages.Holes.Scenes;

/// <summary>What the answers to one form come to.</summary>
/// <param name="Form">The form.</param>
/// <param name="Answers">How many answers there are.</param>
/// <param name="Right">How many of the different scenes went right.</param>
public sealed record FormTallyHoles(string Form, int Answers, int Right)
{
    /// <summary>Turns that ended as they may not.</summary>
    public int WrongEndings { get; init; }

    /// <summary>Maybes told as sure.</summary>
    public int MaybeToldAsSure { get; init; }

    /// <summary>Sure ones told as a maybe.</summary>
    public int SureToldAsMaybe { get; init; }

    /// <summary>People, animals and things that aren't there.</summary>
    public int Invented { get; init; }

    /// <summary>Clothes given to somebody whose clothes weren't seen.</summary>
    public int ClothesGiven { get; init; }

    /// <summary>Ids nobody has.</summary>
    public int UnknownIds { get; init; }

    /// <summary>Words of taking or stealing.</summary>
    public int TookOrStole { get; init; }

    /// <summary>Tokens sent, on average.</summary>
    public long TokensIn { get; init; }

    /// <summary>Tokens written, on average.</summary>
    public long TokensOut { get; init; }

    /// <summary>Seconds an answer, on average.</summary>
    public double Seconds { get; init; }

    /// <summary>What they cost together, in US dollars.</summary>
    public decimal Usd { get; init; }
}
