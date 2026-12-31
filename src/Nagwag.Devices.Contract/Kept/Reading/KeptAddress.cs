using System.Globalization;

namespace Nagwag.Devices.Contract.Kept.Reading;

/// <summary>
/// Where a device's watch photos are read: nagwag://camera/{device}/watch from the first on, and with a start and a
/// place behind it only the ones after that number.
/// </summary>
/// <remarks>
/// Canonical form: each read has one address, so an address is read by writing it again and comparing, never by
/// unescaping or loose matching. It names photos and grants nothing.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
public sealed record KeptAddress(string DeviceId)
{
    /// <summary>The address of every photo from the first the device has on.</summary>
    public string All => $"nagwag://camera/{DeviceId}/watch";

    /// <summary>Both addresses as one template, with the number to read after left open.</summary>
    public string Template => $"{All}{{/start,place}}";

    /// <summary>The address of the photos after this number, or of all of them when there is none.</summary>
    public string WriteAfter(KeptNumber? after) => after is null ? All : $"{All}/{PathOf(after)}";

    /// <summary>
    /// The name one photo has beside the facts of its read. It is no address, since photos are read only in groups.
    /// </summary>
    public string WriteNameOf(KeptNumber number) => $"{All}#{PathOf(number)}";

    /// <summary>
    /// Reads the number to read after from an address on this device, which is none for the one of all photos. Only the
    /// address's one text is taken.
    /// </summary>
    public bool TryRead(string uri, out KeptNumber? after)
    {
        after = null;
        if (string.Equals(uri, All, StringComparison.Ordinal))
            return true;

        // Whatever stands before the number is checked at the end, where the whole address is written again.
        if (uri.Split('/') is not [.., var name, var written])
            return false;
        if (!StartName.TryParse(name, out var start))
            return false;
        if (!long.TryParse(written, NumberStyles.None, CultureInfo.InvariantCulture, out var place) || place < 1)
            return false;

        var read = new KeptNumber(start, place);
        if (!string.Equals(WriteAfter(read), uri, StringComparison.Ordinal))
            return false;

        after = read;
        return true;
    }

    /// <summary>A number as an address holds it.</summary>
    private static string PathOf(KeptNumber number) =>
        string.Create(CultureInfo.InvariantCulture, $"{number.Start}/{number.Place}");
}
