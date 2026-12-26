using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.AlertEye;
using Nagwag.Bench.AlertEye.Messages;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Stops;
using NUnit.Framework;

// Usage: dotnet run --project tests/Nagwag.Bench.AlertEye, from the repository's root, with port 5100 free. It ends
// with 0 when you stopped it, and with 1 when the Eye didn't start or left its alert.
Console.WriteLine(MessageText.Template(AlertEyeText.Starting));
using var stop = new PersonsStop();
try
{
    await using var eye = await PretendEye.StartAsync();
    var run = new AlertRun(eye, Console.Out);
    await run.RaiseAsync();
    return await run.HoldAsync(stop.Token) ? 0 : 1;
}
// The pretend Eye says in plain words what kept it from starting, such as a port that is taken.
catch (AssertionException broken)
{
    Console.Error.WriteLine(broken.Message);
    return 1;
}
