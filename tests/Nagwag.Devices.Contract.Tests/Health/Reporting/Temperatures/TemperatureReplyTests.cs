using LouisAgent.Choices;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Contract.Measuring;
using static Nagwag.Devices.Contract.Health.Reporting.Temperatures.MissingTemperature;
using static Nagwag.Devices.Contract.Health.Reporting.Temperatures.Thermometer;

namespace Nagwag.Devices.Contract.Tests.Health.Reporting.Temperatures;

/// <summary>
/// One temperature is a number with its time, or a reason with neither. Nothing in between can be made, so no reader
/// is ever told a number that is said to be missing.
/// </summary>
public sealed class TemperatureReplyTests
{
    private static readonly DateTimeOffset ReadAt = new(2027, 1, 10, 18, 0, 1, TimeSpan.Zero);
    private static readonly MeasurementReply Number = new(true, 58.532);
    private static readonly MeasurementReply NoNumber = new(false, null);

    /// <summary>A number with its time is kept, and so is a reason.</summary>
    [Test]
    public void ANumberWithItsTime_AndAReason_AreMade()
    {
        var read = Make(PiChip, Number, ReadAt, missing: null);
        var missing = Make(PiChip, NoNumber, readAtUtc: null, Unreadable);

        Assert.Multiple(() =>
        {
            Assert.That((read.Of, read.Celsius.Value, read.ReadAtUtc, read.Missing),
                Is.EqualTo((PiChip, (double?)58.532, (DateTimeOffset?)ReadAt, (MissingTemperature?)null)));
            Assert.That((missing.Of, missing.Celsius.Value, missing.ReadAtUtc, missing.Missing),
                Is.EqualTo((PiChip, (double?)null, (DateTimeOffset?)null, (MissingTemperature?)Unreadable)));
        });
    }

    /// <summary>A number that is said to be missing is refused, and so is a missing one with no reason.</summary>
    [Test]
    public void AReason_StandsOnlyWhereNoNumberDoes() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => Make(PiChip, Number, ReadAt, Unreadable), Refuses("missing"));
            Assert.That(() => Make(PiChip, NoNumber, null, null), Refuses("missing"));
        });

    /// <summary>A number with no time is refused, and so is a time with no number.</summary>
    [Test]
    public void ATime_StandsOnlyBesideANumber() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => Make(PiChip, Number, null, null), Refuses("readAtUtc"));
            Assert.That(() => Make(PiChip, NoNumber, ReadAt, Unreadable), Refuses("readAtUtc"));
        });

    /// <summary>A thermometer and a reason the contract has no name for are refused.</summary>
    [Test]
    public void WhatTheContractHasNoNameFor_IsRefused() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => Make((Thermometer)99, Number, ReadAt, null), Refuses("of"));
            Assert.That(() => Make(PiChip, NoNumber, null, (MissingTemperature)99),
                Refuses("missing"));
        });

    /// <summary>
    /// A number the Pi's chip can't have is refused: too low or too high, by a little or by far, and exactly 0, which
    /// only an empty reading gives.
    /// </summary>
    [Test]
    public void ANumberNoSuchChipCanHave_IsRefused(
        [Values(-20.001, 0, -0.0, 100, 250, -300, 1e300)] double celsius) =>
        Assert.That(() => Make(PiChip, new MeasurementReply(true, celsius), ReadAt, null),
            Refuses("celsius"));

    /// <summary>
    /// The lowest and the highest number it can have are made as they are, and so are the two nearest to 0.
    /// </summary>
    [Test]
    public void ANumberAtTheEdge_IsMade([Values(-20, -0.108, 0.43, 99.999)] double celsius) =>
        Assert.That(Make(PiChip, new MeasurementReply(true, celsius), ReadAt, null).Celsius.Value,
            Is.EqualTo(celsius));

    /// <summary>
    /// Every thermometer has a range of its own. One without would have each of its numbers refused, and with it the
    /// whole of the Eye's health.
    /// </summary>
    [Test]
    public void EveryThermometer_CanGiveSomeNumber() =>
        Assert.That(Enum.GetValues<Thermometer>()
                .Where(of => !Enumerable.Range(-273, 1273).Any(celsius => ThermometerRange.Includes(of, celsius))),
            Is.Empty);

    /// <summary>
    /// The camera's chip can be anywhere from 1 °C to 127, both included. One that says it is colder or hotter than
    /// that has said nothing.
    /// </summary>
    [TestCase(-20, false)]
    [TestCase(0, false)]
    [TestCase(0.999, false)]
    [TestCase(1, true)]
    [TestCase(46, true)]
    [TestCase(80, true)]
    [TestCase(81, true)]
    [TestCase(127, true)]
    [TestCase(127.001, false)]
    [TestCase(128, false)]
    [TestCase(250, false)]
    [TestCase(double.NaN, false)]
    public void TheCamera_CanGiveOnlyTheseNumbers(double celsius, bool canGive) =>
        Assert.That(ThermometerRange.Includes(CameraChip, celsius), Is.EqualTo(canGive));

    /// <summary>
    /// These are all the names there are of a thermometer, a reason and a stage of the heat, so one more of any must be
    /// named here too.
    /// </summary>
    [Test]
    public void TheNames_AreTheseAlone() =>
        Assert.Multiple(() =>
        {
            Assert.That(Enum.GetValues<Thermometer>().Select(of => of.Wire()),
                Is.EqualTo(new[] { "pi_chip", "camera_chip" }));
            Assert.That(Enum.GetValues<MissingTemperature>().Select(missing => missing.Wire()),
                Is.EqualTo(new[] { "unreadable", "resting", "not_read_yet" }));
            Assert.That(Enum.GetValues<WarmthStage>().Select(stage => stage.Wire()),
                Is.EqualTo(new[] { "normal", "slowed", "stopped" }));
        });

    /// <summary>One temperature with no limits beside it, which say nothing of the rest.</summary>
    private static TemperatureReply Make(Thermometer of, MeasurementReply celsius, DateTimeOffset? readAtUtc,
        MissingTemperature? missing) => new(of, celsius, readAtUtc, missing, limits: null);

    /// <summary>A refusal that names what was wrong.</summary>
    private static NUnit.Framework.Constraints.Constraint Refuses(string what) =>
        Throws.TypeOf<ArgumentException>().With.Property("ParamName").EqualTo(what);
}
