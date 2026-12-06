namespace Nagwag.Devices.Service.Frames;

/// <summary>
/// Writes a picture's address on this device, nagwag://camera/{device}/frames/{capture}, and reads one back only when
/// it is that very text.
/// </summary>
/// <remarks>
/// Canonical form: each picture has one address, so an address is read by writing it again and comparing, never by
/// taking it apart with Uri, the SDK's template matching or unescaping, which each forgive some differences. So a
/// refused address and a picture no longer held can get the same answer, and a wrong address never finds another.
/// </remarks>
public sealed record FrameAddress(string DeviceId)
{
    private const string Root = "nagwag://camera/";
    private const string Frames = "/frames/";

    /// <summary>The address of this capture on this device.</summary>
    public string Write(FrameId captureId) => $"{Prefix}{captureId}";

    /// <summary>Reads the capture's id from an address on this device, only when the address is its one text.</summary>
    public bool TryRead(string uri, out FrameId captureId)
    {
        captureId = default;
        var prefix = Prefix;
        if (!uri.StartsWith(prefix, StringComparison.Ordinal))
            return false;
        if (!FrameId.TryParse(uri[prefix.Length..], out var read))
            return false;
        if (!string.Equals(Write(read), uri, StringComparison.Ordinal))
            return false;

        captureId = read;
        return true;
    }

    /// <summary>Everything in this device's addresses before the capture's id.</summary>
    /// <summary>Every picture's address on this device, as a template with the capture's id left open.</summary>
    public string Template => $"{Prefix}{{captureId}}";

    private string Prefix => $"{Root}{DeviceId}{Frames}";
}
