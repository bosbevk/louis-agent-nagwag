namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Chat;

/// <summary>
/// What one call the model made came to: what the model read of it, empty when nothing came back, and whether a person
/// was asked first.
/// </summary>
internal sealed record CallOutcome(string Read, bool AskedAPerson);
