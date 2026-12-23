namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Stops;

/// <summary>
/// A screen that does something the first time a line with these words is written, so a test can act at that very
/// moment of a run.
/// </summary>
internal sealed class WatchedScreen(string words, Action act) : StringWriter
{
    private bool _done;

    /// <inheritdoc />
    public override void WriteLine(string? value)
    {
        base.WriteLine(value);
        if (_done || value?.Contains(words, StringComparison.Ordinal) != true) return;

        _done = true;
        act();
    }
}
