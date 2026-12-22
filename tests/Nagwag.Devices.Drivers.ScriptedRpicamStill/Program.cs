using System.Globalization;
using LouisAgent.Choices;
using Nagwag.Devices.Drivers.ScriptedRpicamStill;

// The process id goes down first, before anything can fail, on a line of its own after any earlier child's, so the
// test can always see every child it started gone.
string? idFile = Environment.GetEnvironmentVariable(StillScript.IdFileVariable);
if (idFile is not null)
    File.AppendAllText(idFile, $"{Environment.ProcessId.ToString(CultureInfo.InvariantCulture)}\n");

// The scenario is matched to its wire name exactly, as a protocol between the test and this stand-in is.
string? named = Environment.GetEnvironmentVariable(StillScript.ScenarioVariable);
RpicamScenario? scenario = Enum.GetValues<RpicamScenario>().Cast<RpicamScenario?>()
    .SingleOrDefault(known => string.Equals(known!.Value.Wire(), named, StringComparison.Ordinal));
if (scenario is null)
{
    await Console.Error.WriteLineAsync(StillScript.UnknownScenario);
    return StillScript.UnknownScenarioExit;
}

return await StillScript.PlayAsync(scenario.Value);
