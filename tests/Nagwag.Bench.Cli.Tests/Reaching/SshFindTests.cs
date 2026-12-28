using Nagwag.Bench.Cli.Reaching;

namespace Nagwag.Bench.Cli.Tests.Reaching;

/// <summary>Which ssh is started: the system's own first, and never one that lies in the current folder.</summary>
public sealed class SshFindTests
{
    private string _base = "";

    private string System => Path.Combine(_base, "system");

    private string Elsewhere => Path.Combine(_base, "elsewhere");

    private string Current => Path.Combine(_base, "current");

    [SetUp]
    public void MakeTheFolders() => _base = Directory.CreateTempSubdirectory("bench-ssh-").FullName;

    [TearDown]
    public void DeleteThem() => Directory.Delete(_base, recursive: true);

    [Test]
    public void TheSystemsOwn_ComesFirst()
    {
        var own = Plant(Path.Combine(System, "OpenSSH"));
        Plant(Elsewhere);

        Assert.That(SshCommand.Find(System, Elsewhere, Current), Is.EqualTo(own));
    }

    [Test]
    public void WithoutIt_OneOnThePath_IsTaken()
    {
        var other = Plant(Elsewhere);

        Assert.That(SshCommand.Find(System, Elsewhere, Current), Is.EqualTo(other));
    }

    [Test]
    public void OneInTheCurrentFolder_IsNeverTaken()
    {
        Plant(Current);
        var path = string.Join(Path.PathSeparator, ".", "", Current, Current + Path.DirectorySeparatorChar);

        Assert.That(SshCommand.Find(System, path, Current), Is.Null);
    }

    private static string Plant(string folder)
    {
        Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, "ssh.exe");
        File.WriteAllText(file, "");
        return file;
    }
}
