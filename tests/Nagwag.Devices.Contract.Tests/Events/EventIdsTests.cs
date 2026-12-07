using Nagwag.Devices.Contract.Events;

namespace Nagwag.Devices.Contract.Tests.Events;

/// <summary>
/// The event's id and the alert request's id: each new one is set and its own, each equals a copy of itself, and
/// neither can stand in for the other or for a raw Guid.
/// </summary>
public class EventIdsTests
{
    /// <summary>A new event id is set, and two new ones are never the same.</summary>
    [Test]
    public void NewEventIds_AreSet_AndEachItsOwn()
    {
        var first = DeviceEventId.New();
        var second = DeviceEventId.New();

        Assert.Multiple(() =>
        {
            Assert.That(first.IsValid, Is.True);
            Assert.That(second.IsValid, Is.True);
            Assert.That(first, Is.Not.EqualTo(second));
        });
    }

    /// <summary>A new request id is set, and two new ones are never the same.</summary>
    [Test]
    public void NewRequestIds_AreSet_AndEachItsOwn()
    {
        var first = AlertRequestId.New();
        var second = AlertRequestId.New();

        Assert.Multiple(() =>
        {
            Assert.That(first.IsValid, Is.True);
            Assert.That(second.IsValid, Is.True);
            Assert.That(first, Is.Not.EqualTo(second));
        });
    }

    /// <summary>A default id, which C# can always make for a value type, is never a valid one.</summary>
    [Test]
    public void ADefaultId_IsNotValid()
    {
        Assert.Multiple(() =>
        {
            Assert.That(default(DeviceEventId).IsValid, Is.False);
            Assert.That(default(AlertRequestId).IsValid, Is.False);
        });
    }

    /// <summary>An id equals a copy of itself, and finds its entry as a dictionary's key.</summary>
    [Test]
    public void AnId_EqualsItsCopy_AndWorksAsAKey()
    {
        var id = DeviceEventId.New();
        var copy = id;
        var records = new Dictionary<DeviceEventId, string> { [id] = "front-yard" };

        Assert.Multiple(() =>
        {
            Assert.That(copy, Is.EqualTo(id));
            Assert.That(copy.GetHashCode(), Is.EqualTo(id.GetHashCode()));
            Assert.That(records[copy], Is.EqualTo("front-yard"));
        });
    }

    /// <summary>An id's text is its Guid's, so a log line shows which event or request it was.</summary>
    [Test]
    public void AnIdsText_IsAGuid() =>
        Assert.Multiple(() =>
        {
            Assert.That(Guid.TryParse(DeviceEventId.New().ToString(), out var eventGuid), Is.True);
            Assert.That(eventGuid, Is.Not.EqualTo(Guid.Empty));
            Assert.That(Guid.TryParse(AlertRequestId.New().ToString(), out var requestGuid), Is.True);
            Assert.That(requestGuid, Is.Not.EqualTo(Guid.Empty));
        });

    /// <summary>
    /// Neither id converts to the other or to or from a Guid, so a request's id can never be handed where an event's
    /// is wanted.
    /// </summary>
    [TestCase(typeof(DeviceEventId))]
    [TestCase(typeof(AlertRequestId))]
    public void AnId_HasNoConversion_AndNoPublicConstructorFromAGuid(Type id)
    {
        var conversions = id.GetMethods().Where(method => method.Name is "op_Implicit" or "op_Explicit");
        var fromGuid = id.GetConstructor([typeof(Guid)]);

        Assert.Multiple(() =>
        {
            Assert.That(conversions, Is.Empty);
            Assert.That(fromGuid, Is.Null);
            Assert.That(typeof(DeviceEventId).IsAssignableFrom(typeof(AlertRequestId)), Is.False);
            Assert.That(typeof(AlertRequestId).IsAssignableFrom(typeof(DeviceEventId)), Is.False);
        });
    }
}
