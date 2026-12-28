using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Movements.Hearing;
using Nagwag.Packs.Watch.Noticing;

namespace Nagwag.Packs.Watch.Tests.Movements.Hearing;

/// <summary>A hearer that does whatever the test says with everything it hears, which it names.</summary>
internal sealed class ScriptedHearer(Action<string> hear) : IEventHearer
{
    /// <inheritdoc />
    public void Hear(Notice notice) => hear("notice");

    /// <inheritdoc />
    public void Hear(PhotoUse use) => hear("photo");

    /// <inheritdoc />
    public void HearTheEnd() => hear("end");

    /// <inheritdoc />
    public void HearAnotherEye() => hear("another Eye");
}
