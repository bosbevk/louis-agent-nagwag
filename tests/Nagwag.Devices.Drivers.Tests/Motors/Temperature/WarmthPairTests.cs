using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors.Temperature;

namespace Nagwag.Devices.Drivers.Tests.Motors.Temperature;

/// <summary>What stands against both motors' warmth gives the head one reason.</summary>
public sealed class WarmthPairTests
{
    /// <summary>
    /// Each of the sixteen pairs gives its first reason: a motor that is too warm, whichever it is, then the pan's
    /// probe, then the tilt's.
    /// </summary>
    [TestCase(null, null, null)]
    [TestCase(null, PartReason.Overheated, PartReason.Overheated)]
    [TestCase(null, PartReason.NoResponse, PartReason.NoResponse)]
    [TestCase(null, PartReason.BadReadings, PartReason.BadReadings)]
    [TestCase(PartReason.Overheated, null, PartReason.Overheated)]
    [TestCase(PartReason.Overheated, PartReason.Overheated, PartReason.Overheated)]
    [TestCase(PartReason.Overheated, PartReason.NoResponse, PartReason.Overheated)]
    [TestCase(PartReason.Overheated, PartReason.BadReadings, PartReason.Overheated)]
    [TestCase(PartReason.NoResponse, null, PartReason.NoResponse)]
    [TestCase(PartReason.NoResponse, PartReason.Overheated, PartReason.Overheated)]
    [TestCase(PartReason.NoResponse, PartReason.NoResponse, PartReason.NoResponse)]
    [TestCase(PartReason.NoResponse, PartReason.BadReadings, PartReason.NoResponse)]
    [TestCase(PartReason.BadReadings, null, PartReason.BadReadings)]
    [TestCase(PartReason.BadReadings, PartReason.Overheated, PartReason.Overheated)]
    [TestCase(PartReason.BadReadings, PartReason.NoResponse, PartReason.BadReadings)]
    [TestCase(PartReason.BadReadings, PartReason.BadReadings, PartReason.BadReadings)]
    public void EveryPair_GivesItsFirstReason(PartReason? pan, PartReason? tilt, PartReason? first) =>
        Assert.That(new WarmthPair(pan, tilt).First?.Reason, Is.EqualTo(first));
}
