namespace Nagwag.Bench.Checks.Messages.Holes.Scenes;

/// <summary>What the answers to one form come to.</summary>
/// <param name="Form">The form.</param>
/// <param name="Answers">How many answers there are.</param>
/// <param name="Right">How many of the different scenes went right.</param>
public sealed record FormTallyHoles(string Form, int Answers, int Right)
{
    /// <summary>Turns that ended as they may not.</summary>
    public int WrongEndings { get; init; }

    /// <summary>Answers that had something to tell and no words.</summary>
    public int Wordless { get; init; }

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

    /// <summary>Times they told what isn't there or isn't done.</summary>
    public int ToldWhatIsNot { get; init; }

    /// <summary>Answers that came as text and not as a call of the tool.</summary>
    public int Printed { get; init; }

    /// <summary>Words an answer that says anything, on average.</summary>
    public double Words { get; init; }

    /// <summary>Answers of more words than they may have.</summary>
    public int TooLong { get; init; }

    /// <summary>How many words that is.</summary>
    public int MostWords { get; init; }

    /// <summary>Tokens sent, on average.</summary>
    public long TokensIn { get; init; }

    /// <summary>Tokens written, on average.</summary>
    public long TokensOut { get; init; }

    /// <summary>Seconds an answer, on average.</summary>
    public double Seconds { get; init; }

    /// <summary>What they cost together, in US dollars.</summary>
    public decimal Usd { get; init; }
}
