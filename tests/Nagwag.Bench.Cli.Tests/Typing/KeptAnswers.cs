using Nagwag.Bench.Cli.Typing;

namespace Nagwag.Bench.Cli.Tests.Typing;

/// <summary>Keeps which of the program's own answers a typed line brought.</summary>
internal sealed class KeptAnswers : ITypedAnswers
{
    /// <summary>Each answer by its name, in order.</summary>
    public List<string> Given { get; } = [];

    /// <inheritdoc />
    public void Quiet() => Given.Add(nameof(Quiet));

    /// <inheritdoc />
    public void Listen() => Given.Add(nameof(Listen));

    /// <summary>Whether there is an offered photo to open; none until a test says so.</summary>
    public bool HasPhoto { get; set; }

    /// <summary>Whether the offer of one is the last thing that was said.</summary>
    public bool IsOfferLast { get; set; }

    /// <inheritdoc />
    public bool TryShowPhoto(bool onlyJustOffered)
    {
        Given.Add(onlyJustOffered ? "just offered" : "any offered");
        return onlyJustOffered ? IsOfferLast : HasPhoto;
    }

    /// <summary>What stands before the next line that goes to the AI; nothing until a test says so.</summary>
    public string Told { get; set; } = "";

    /// <summary>The lines that something could be put before, in order.</summary>
    public List<string> Sent { get; } = [];

    /// <inheritdoc />
    public string PutToldBefore(string line)
    {
        Sent.Add(line);
        return Told + line;
    }

    /// <inheritdoc />
    public void ForgetOffer() => Given.Add(nameof(ForgetOffer));

    /// <inheritdoc />
    public void SayEyeIsAway() => Given.Add(nameof(SayEyeIsAway));

    /// <inheritdoc />
    public void SayAnotherEye() => Given.Add(nameof(SayAnotherEye));
}
