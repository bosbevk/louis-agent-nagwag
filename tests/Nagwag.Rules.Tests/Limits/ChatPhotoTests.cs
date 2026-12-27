using Microsoft.Extensions.Configuration;
using Nagwag.Rules.Tests.Projects.Adapters;

namespace Nagwag.Rules.Tests.Limits;

/// <summary>
/// Keeps the chat from taking photos by itself for as long as the Eye keeps no place for the photo of somebody who just
/// moved, since the chat's own could take it. The Eye keeps none while its start has the check that says so.
/// </summary>
public sealed class ChatPhotoTests
{
    /// <summary>The start's check, which stands only while the Eye keeps no place.</summary>
    private const string StartsCheck =
        "src/Nagwag.Devices.Service/Hosting/Fitting/Checking/MovementPhotoValidator.cs";

    /// <summary>The settings the chat ships with.</summary>
    private const string ChatsSettings = "src/Nagwag.Bench.Cli/appsettings.json";

    /// <summary>The setting that lets the chat open photos by itself.</summary>
    private const string OpenByThemselves = "Pictures:OpenByThemselves";

    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>While the start's check stands, the chat's settings say false, or have no such key.</summary>
    [Test]
    public void UntilTheEyeKeepsAPlace_TheChatOpensNoPhotoByItself() =>
        Assert.That(ChatOpensPhotosTooEarly(RepositoryFiles.FindRoot()), Is.False,
            $"{ChatsSettings} may turn {OpenByThemselves} on only once the Eye keeps a place for a movement's photo");

    /// <summary>
    /// Both files are where this looks for them, so it can't pass by reading nothing. Once the Eye keeps a place, the
    /// start's check goes and this whole class with it.
    /// </summary>
    [TestCase(StartsCheck)]
    [TestCase(ChatsSettings)]
    public void BothFiles_AreThere(string path) =>
        Assert.That(File.Exists(Path.Combine(RepositoryFiles.FindRoot(), path)), path);

    /// <summary>Beside the check, anything but false or no key at all is too early.</summary>
    [TestCase("""{ "Pictures": { "OpenByThemselves": true } }""", true)]
    [TestCase("""{ "Pictures": { "OpenByThemselves": "True" } }""", true)]
    [TestCase("""{ "pictures:openbythemselves": true }""", true)]
    [TestCase("""{ "Pictures": { "OpenByThemselves": "often" } }""", true)]
    [TestCase("""{ "Pictures": { "OpenByThemselves": false } }""", false)]
    [TestCase("""{ "Pictures": { "GoToClaude": true } }""", false)]
    public void BesideTheStartsCheck_OnlyFalseOrNoKey_Passes(string settings, bool tooEarly)
    {
        Plant(StartsCheck, "");
        Plant(ChatsSettings, settings);

        Assert.That(ChatOpensPhotosTooEarly(_base), Is.EqualTo(tooEarly));
    }

    /// <summary>Once the start's check is gone, the chat may open them.</summary>
    [Test]
    public void WithTheStartsCheckGone_TheChatMayOpenThem()
    {
        Plant(ChatsSettings, """{ "Pictures": { "OpenByThemselves": true } }""");

        Assert.That(ChatOpensPhotosTooEarly(_base), Is.False);
    }

    /// <summary>Whether the chat's settings let it open photos while the start's check still stands.</summary>
    private static bool ChatOpensPhotosTooEarly(string root)
    {
        if (!File.Exists(Path.Combine(root, StartsCheck)))
            return false;

        // Read as the chat reads it, so a key in another case or written flat counts too.
        using var file = File.OpenRead(Path.Combine(root, ChatsSettings));
        var setting = new ConfigurationBuilder().AddJsonStream(file).Build().GetSection(OpenByThemselves);
        bool isOff = bool.TryParse(setting.Value, out bool opens) && !opens;
        return setting.Exists() && !isOff;
    }

    /// <summary>Writes a file, and its folder, into this test's own planted tree.</summary>
    private void Plant(string relativePath, string content) =>
        HardwareLibrariesTests.Plant(_base, relativePath, content);
}
