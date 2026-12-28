using System.Diagnostics.CodeAnalysis;

namespace Nagwag.Devices.Service.Frames.Strip.Jpeg;

/// <summary>
/// A picture that isn't of the one kind of JPEG the strip can be joined to, is damaged, or has a size no strip's words
/// fit.
/// </summary>
internal sealed class UnknownPhotoException : Exception
{
    /// <summary>Refuses the picture unless this holds.</summary>
    public static void ThrowUnless([DoesNotReturnIf(false)] bool holds)
    {
        if (!holds)
            throw new UnknownPhotoException();
    }
}
