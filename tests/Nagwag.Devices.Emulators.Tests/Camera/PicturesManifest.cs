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
internal sealed record PictureLicense(string Name, string? Url);
