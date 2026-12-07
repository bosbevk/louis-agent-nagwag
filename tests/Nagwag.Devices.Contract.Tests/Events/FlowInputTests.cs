using System.Reflection;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Events;

namespace Nagwag.Devices.Contract.Tests.Events;

/// <summary>
/// What the event flow brings the camera: an event's outcome or an alert's control, never a default id, and each
/// kind with the name it travels by.
/// </summary>
public class FlowInputTests
{
    /// <summary>An outcome keeps the event it is for, the event's area and what was decided.</summary>
    [Test]
    public void AnOutcome_KeepsItsEventItsAreaAndItsKind()
    {
        var id = DeviceEventId.New();

        var outcome = new FlowInput.EventOutcome(id, "front-yard", OutcomeKind.Confirmed);

        Assert.Multiple(() =>
        {
            Assert.That(outcome.EventId, Is.EqualTo(id));
            Assert.That(outcome.Area, Is.EqualTo("front-yard"));
            Assert.That(outcome.Kind, Is.EqualTo(OutcomeKind.Confirmed));
        });
    }

    /// <summary>An outcome for a default event id, or with no area, is refused.</summary>
    [Test]
    public void AnOutcome_WithADefaultIdOrNoArea_IsRefused() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => new FlowInput.EventOutcome(default, "front-yard", OutcomeKind.Accepted),
                Throws.ArgumentException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("EventId"));
            Assert.That(() => new FlowInput.EventOutcome(DeviceEventId.New(), " ", OutcomeKind.Accepted),
                Throws.ArgumentException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("Area"));
        });

    /// <summary>A control keeps the request it is about and what it asks.</summary>
    [Test]
    public void AControl_KeepsItsRequestAndItsKind()
    {
        var id = AlertRequestId.New();

        var control = new FlowInput.AlertControl(id, AlertControlKind.Clear);

        Assert.Multiple(() =>
        {
            Assert.That(control.RequestId, Is.EqualTo(id));
            Assert.That(control.Kind, Is.EqualTo(AlertControlKind.Clear));
        });
    }

    /// <summary>A control for a default request id is refused.</summary>
    [Test]
    public void AControl_WithADefaultId_IsRefused() =>
        Assert.That(() => new FlowInput.AlertControl(default, AlertControlKind.Request),
            Throws.ArgumentException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("RequestId"));

    /// <summary>
    /// An outcome and a control are the only two kinds of input, both sealed, and no constructor of the input is
    /// public; its new one is private, beside the copy constructor every record that isn't sealed keeps protected.
    /// </summary>
    [Test]
    public void TheFlowsInputs_AreAnOutcomeOrAControl_AndNoOther()
    {
        var kinds = typeof(FlowInput).GetNestedTypes().Where(type => type.IsSubclassOf(typeof(FlowInput)));
        var constructors = typeof(FlowInput).GetConstructors(BindingFlags.Public | BindingFlags.NonPublic |
                                                             BindingFlags.Instance);

        Assert.Multiple(() =>
        {
            Assert.That(kinds,
                Is.EquivalentTo(new[] { typeof(FlowInput.EventOutcome), typeof(FlowInput.AlertControl) }));
            Assert.That(constructors.Any(constructor => constructor.IsPublic), Is.False);
            Assert.That(constructors.Single(constructor => constructor.GetParameters().Length == 0).IsPrivate,
                Is.True);
            Assert.That(typeof(FlowInput.EventOutcome).IsSealed && typeof(FlowInput.AlertControl).IsSealed, Is.True);
        });
    }

    /// <summary>The five outcomes and the names written on them.</summary>
    [Test]
    public void TheOutcomes_AreFive_EachWithItsWireName() =>
        Assert.That(Enum.GetValues<OutcomeKind>().Select(WireNameOf),
            Is.EqualTo(new[] { "accepted", "confirmed", "not_confirmed", "danger_confirmed", "finished" }));

    /// <summary>The two controls and the names written on them.</summary>
    [Test]
    public void TheControls_AreTwo_EachWithItsWireName() =>
        Assert.That(Enum.GetValues<AlertControlKind>().Select(WireNameOf),
            Is.EqualTo(new[] { "request", "clear" }));

    /// <summary>The name written on a member of an enum, or none.</summary>
    private static string? WireNameOf<TChoice>(TChoice member) where TChoice : struct, Enum =>
        typeof(TChoice).GetField(member.ToString())!.GetCustomAttribute<WireNameAttribute>()?.Name;
}
