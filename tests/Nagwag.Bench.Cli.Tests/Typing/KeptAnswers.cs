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

    /// <summary>Whether a photo with somebody in it was told of; none until a test says so.</summary>
    public bool HasSomebody { get; set; }

    /// <summary>Whether the offer of one still stands.</summary>
    public bool IsOfferStanding { get; set; }

    /// <inheritdoc />
    public bool TryShowPhoto(WhichPhoto which)
    {
        Given.Add($"{which}");
        // Asking for the newest is always answered, if only with that there is none.
        return which switch
        {
            WhichPhoto.Offered => IsOfferStanding,
            WhichPhoto.OfSomebody => HasSomebody,
            _ => true
        };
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

    /// <summary>Whether somebody sees to it that only the kept events are looked in.</summary>
    public bool HoldsTheTools { get; init; } = true;

    /// <summary>Whether the last line to the AI was held to them; none before one was.</summary>
    public bool? IsOfKeptAlone { get; private set; }

    /// <inheritdoc />
    public bool TryKeepToEvents(bool only)
    {
        if (HoldsTheTools) IsOfKeptAlone = only;
        return HoldsTheTools;
    }

    /// <inheritdoc />
    public void ForgetOffer() => Given.Add(nameof(ForgetOffer));

    /// <inheritdoc />
    public void SayEyeIsAway() => Given.Add(nameof(SayEyeIsAway));

    /// <inheritdoc />
    public void SayAnotherEye() => Given.Add(nameof(SayAnotherEye));
}
