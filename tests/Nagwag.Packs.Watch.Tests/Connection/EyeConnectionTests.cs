using Nagwag.Packs.Watch.Connection;

namespace Nagwag.Packs.Watch.Tests.Connection;

/// <summary>Who may use the pack's connection to an Eye.</summary>
public sealed class EyeConnectionTests
{
    /// <summary>Only the pack itself can, never a program that uses the pack.</summary>
    [Test]
    public void AConnection_IsThePacksOwn() => Assert.That(typeof(EyeConnection).IsVisible, Is.False);
}
