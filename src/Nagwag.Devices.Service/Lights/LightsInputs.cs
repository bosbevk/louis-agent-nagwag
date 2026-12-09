using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Drivers.InfraredLights.Notes;

namespace Nagwag.Devices.Service.Lights;

/// <summary>
/// What the service gives the lights' driver as it makes it: the log its notes go to, where its history lives with
/// the writer for it, and the device's clock.
/// </summary>
public sealed record LightsInputs(IProtectionJournal Journal, HistoryLocation History, TimeProvider Time);
