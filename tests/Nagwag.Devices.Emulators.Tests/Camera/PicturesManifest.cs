namespace Nagwag.Devices.Emulators.Tests.Camera;

/// <summary>The pretend camera's pictures.json: what the pictures are, and each one in turn.</summary>
internal sealed record PicturesManifest(string About, IReadOnlyList<ManifestPicture> Pictures);

/// <summary>One picture: its file, what it shows, what should be seen in it, and where it came from.</summary>
internal sealed record ManifestPicture(
    string Image,
    string Scenario,
    IReadOnlyList<ExpectedObservation> Expected,
    PictureSource Source);

/// <summary>Something that should be seen in a picture, how many, and the range where the count is unclear.</summary>
internal sealed record ExpectedObservation(string Type, int Count, IReadOnlyList<int>? CountRange);

/// <summary>Where a picture came from: its author, its page and its licence.</summary>
internal sealed record PictureSource(string Title, string Author, string Page, PictureLicense License);

/// <summary>A picture's licence by name, with the link to its terms where it has any.</summary>
internal sealed record PictureLicense(string Name, string? Url)
{
    /// <summary>
    /// The licences Nagwag redistributes pictures under, each with its own terms' link: public domain, CC0, and every
    /// version of CC BY and CC BY-SA. None forbids commercial use or changes.
    /// </summary>
    private static readonly Dictionary<string, string?> Allowed = new(StringComparer.Ordinal)
    {
        ["Public domain"] = null,
        ["CC0 1.0"] = "https://creativecommons.org/publicdomain/zero/1.0/",
        ["CC BY 2.0"] = "https://creativecommons.org/licenses/by/2.0/",
        ["CC BY 2.5"] = "https://creativecommons.org/licenses/by/2.5/",
        ["CC BY 3.0"] = "https://creativecommons.org/licenses/by/3.0/",
        ["CC BY 4.0"] = "https://creativecommons.org/licenses/by/4.0/",
        ["CC BY-SA 2.0"] = "https://creativecommons.org/licenses/by-sa/2.0/",
        ["CC BY-SA 2.5"] = "https://creativecommons.org/licenses/by-sa/2.5/",
        ["CC BY-SA 3.0"] = "https://creativecommons.org/licenses/by-sa/3.0/",
        ["CC BY-SA 4.0"] = "https://creativecommons.org/licenses/by-sa/4.0/"
    };

    /// <summary>
    /// Whether Nagwag may keep and pass the picture on: an allowed licence, named with its own terms.
    /// </summary>
    public bool IsRedistributable => Allowed.TryGetValue(Name, out var terms) && terms == Url;
}
