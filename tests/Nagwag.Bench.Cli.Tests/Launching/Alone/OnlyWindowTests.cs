using Nagwag.Bench.Cli.Launching.Alone;

namespace Nagwag.Bench.Cli.Tests.Launching.Alone;

/// <summary>One window has an Eye at a time, and where no file can be made nobody is kept from watching.</summary>
[Platform("Win")]
public sealed class OnlyWindowTests
{
    private static readonly Uri Eye = new("http://127.0.0.1:5100/mcp");

    private string _folder = "";

    /// <summary>A folder of the test's own in place of the person's.</summary>
    [SetUp]
    public void MakeFolder() => _folder = Directory.CreateTempSubdirectory("only-window-").FullName;

    /// <summary>Takes it away again.</summary>
    [TearDown]
    public void RemoveFolder() => Directory.Delete(_folder, recursive: true);

    /// <summary>The second is told so, by whichever name of this computer it asks, until the first is closed.</summary>
    [TestCase("http://127.0.0.1:5100/mcp")]
    [TestCase("http://localhost:5100/mcp")]
    public void ASecondWindow_IsTheSecond_UntilTheFirstCloses(string address)
    {
        bool whileOpen;
        using (var first = OnlyWindow.Take(_folder, Eye))
        {
            Assert.That(first.IsSecond, Is.False);
            using var second = OnlyWindow.Take(_folder, new Uri(address));
            whileOpen = second.IsSecond;
        }

        using var next = OnlyWindow.Take(_folder, new Uri(address));
        Assert.That((whileOpen, next.IsSecond), Is.EqualTo((true, false)));
    }

    /// <summary>Another Eye has a window of its own.</summary>
    [TestCase("http://127.0.0.1:5101/mcp")]
    [TestCase("https://eye.example:5100/mcp")]
    [TestCase("https://[2001:db8::1]:5100/mcp")]
    public void AnotherEye_HasItsOwnWindow(string address)
    {
        using var first = OnlyWindow.Take(_folder, Eye);
        using var other = OnlyWindow.Take(_folder, new Uri(address));
        using var again = OnlyWindow.Take(_folder, new Uri(address));

        Assert.That((other.IsSecond, again.IsSecond), Is.EqualTo((false, true)));
    }

    /// <summary>With no folder to go by, or a file in its place, the window watches all the same.</summary>
    [Test]
    public void WhereNoFileCanBeMade_ItWatches()
    {
        File.WriteAllText(Path.Combine(_folder, "louis-agent Eye"), "");

        string?[] places = [null, "half/a/path", _folder];
        var seconds = places.Select(place =>
        {
            using var window = OnlyWindow.Take(place, Eye);
            return window.IsSecond;
        });

        Assert.That(seconds, Has.All.False);
    }
}
