using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Tests.Control.Presence.Nights;

/// <summary>What came of one reading: the state it was taken in, and whether it opened an event.</summary>
internal sealed record NightMoment(StateTicket Ticket, bool HasOpened);
