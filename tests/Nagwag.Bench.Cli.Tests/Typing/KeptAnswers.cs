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

    /// <inheritdoc />
    public void SayEyeIsAway() => Given.Add(nameof(SayEyeIsAway));

    /// <inheritdoc />
    public void SayAnotherEye() => Given.Add(nameof(SayAnotherEye));
}
