using System.Text.Json;

namespace Nagwag.Devices.Emulators.Tests.Camera;

/// <summary>
/// Every picture the pretend camera can show has its entry in pictures.json, with where it came from and its licence,
/// and every entry has its picture. Read from the pictures the build copied beside the tests.
/// </summary>
public class PicturesManifestTests
{
    /// <summary>The pictures' folder, as the build copied it beside the tests.</summary>
    private static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "Camera", "Pictures");

    /// <summary>Every picture in the folder is listed once, and every listed picture is in the folder.</summary>
    [Test]
    public void EveryPicture_HasOneEntry_AndEveryEntryItsPicture()
    {
        var onDisk = PictureNames();
        var listed = Manifest().Pictures.Select(picture => picture.Image).ToArray();

        Assert.Multiple(() =>
        {
            Assert.That(onDisk, Is.Not.Empty);
            Assert.That(listed, Is.Unique);
            Assert.That(listed, Is.EquivalentTo(onDisk));
        });
    }

    /// <summary>Each entry says what it shows, who made it, where it came from and under which licence.</summary>
    [Test]
    public void EveryEntry_NamesItsScenario_ItsSource_AndItsLicence()
    {
        Assert.Multiple(() =>
        {
            foreach (var picture in Manifest().Pictures)
            {
                Assert.That(picture.Scenario, Is.Not.Empty, picture.Image);
                Assert.That(picture.Source.Author, Is.Not.Empty, picture.Image);
                Assert.That(picture.Source.Page, Does.StartWith("https://"), picture.Image);
                Assert.That(picture.Source.License.Name, Is.Not.Empty, picture.Image);
            }
        });
    }

    /// <summary>Every picture is under a licence Nagwag may redistribute, named with its own terms' link.</summary>
    [Test]
    public void EveryLicence_IsOneNagwagMayRedistribute()
    {
        Assert.Multiple(() =>
        {
            foreach (var picture in Manifest().Pictures)
                Assert.That(picture.Source.License.IsRedistributable, Is.True, picture.Image);
        });
    }

    /// <summary>
    /// Public domain, CC0, CC BY and CC BY-SA may be redistributed, each with the link to its own terms; nothing else
    /// may, a licence that forbids commercial use or changes most of all.
    /// </summary>
    [TestCase("Public domain", null, true)]
    [TestCase("CC0 1.0", "https://creativecommons.org/publicdomain/zero/1.0/", true)]
    [TestCase("CC BY 2.0", "https://creativecommons.org/licenses/by/2.0/", true)]
    [TestCase("CC BY-SA 4.0", "https://creativecommons.org/licenses/by-sa/4.0/", true)]
    [TestCase("CC BY-NC 4.0", "https://creativecommons.org/licenses/by-nc/4.0/", false)]
    [TestCase("CC BY-ND 4.0", "https://creativecommons.org/licenses/by-nd/4.0/", false)]
    [TestCase("CC BY-NC-SA 2.0", "https://creativecommons.org/licenses/by-nc-sa/2.0/", false)]
    [TestCase("CC BY 4.0", "https://creativecommons.org/licenses/by-nc/4.0/", false)]
    [TestCase("Public domain", "https://creativecommons.org/licenses/by-nc/4.0/", false)]
    [TestCase("All rights reserved", null, false)]
    public void ALicence_IsRedistributable_OnlyWhenItIsOneNagwagAllows(string name, string? url, bool allowed)
    {
        var licence = new PictureLicense(name, url);

        Assert.That(licence.IsRedistributable, Is.EqualTo(allowed));
    }

    /// <summary>
    /// Each expected observation names its type and a count of nothing or more, inside its range where one is given.
    /// </summary>
    [Test]
    public void EveryExpectedObservation_HasATypeAndACountInsideItsRange()
    {
        Assert.Multiple(() =>
        {
            var observations = Manifest().Pictures.SelectMany(picture =>
                picture.Expected.Select(seen => (picture.Image, Seen: seen)));

            foreach (var (image, seen) in observations)
            {
                Assert.That(seen.Type, Is.Not.Empty, image);
                Assert.That(seen.Count, Is.GreaterThanOrEqualTo(0), image);
                if (seen.CountRange is null)
                    continue;

                Assert.That(seen.CountRange, Has.Count.EqualTo(2), image);
                Assert.That(seen.Count, Is.InRange(seen.CountRange[0], seen.CountRange[^1]), image);
            }
        });
    }

    /// <summary>The empty garden expects nothing at all: no one is there to be seen.</summary>
    [Test]
    public void TheEmptyGarden_ExpectsNothing()
    {
        var garden = Manifest().Pictures.Single(picture => picture.Image == "night-001.jpg");

        Assert.That(garden.Expected, Is.Empty);
    }

    /// <summary>Every picture is a JPEG: its first two bytes are FF D8.</summary>
    [Test]
    public void EveryPicture_IsAJpeg()
    {
        Assert.Multiple(() =>
        {
            foreach (var name in PictureNames())
            {
                var start = File.ReadAllBytes(Path.Combine(Folder, name))[..2];
                Assert.That(start, Is.EqualTo(new byte[] { 0xFF, 0xD8 }), name);
            }
        });
    }

    /// <summary>The names of the pictures in the folder.</summary>
    private static string[] PictureNames() =>
        Directory.GetFiles(Folder, "*.jpg").Select(path => Path.GetFileName(path)).ToArray();

    /// <summary>The manifest, read through its records.</summary>
    private static PicturesManifest Manifest()
    {
        var json = File.ReadAllText(Path.Combine(Folder, "pictures.json"));
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        return JsonSerializer.Deserialize<PicturesManifest>(json, options)!;
    }
}
