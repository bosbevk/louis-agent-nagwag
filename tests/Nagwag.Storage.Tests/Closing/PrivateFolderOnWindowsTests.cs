using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using Nagwag.Storage.Closing;
using Nagwag.Storage.Failures;
using Nagwag.Testing;

namespace Nagwag.Storage.Tests.Closing;

/// <summary>
/// On Windows a private folder lets in the person, Windows itself and its administrators, whatever the folder above
/// hands down.
/// </summary>
[Platform("Win", Reason = "Linux has no such lists: a folder there is for its own user alone.")]
[SupportedOSPlatform("windows")]
public sealed class PrivateFolderOnWindowsTests
{
    /// <summary>Everybody with an account on the computer.</summary>
    private static readonly SecurityIdentifier Users = new(WellKnownSidType.BuiltinUsersSid, null);

    /// <summary>Everybody at all.</summary>
    private static readonly SecurityIdentifier Everybody = new(WellKnownSidType.WorldSid, null);

    private string _above = "";
    private string _path = "";

    /// <summary>The person running the tests, Windows itself, and its administrators.</summary>
    private static IdentityReference[] TheThree =>
    [
        WindowsIdentity.GetCurrent().User!,
        new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
        new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null)
    ];

    /// <summary>Each test works in a folder of its own, where any account may read whatever is in it.</summary>
    [SetUp]
    public void MakeTheFolderAbove()
    {
        _above = Directory.CreateTempSubdirectory("nagwag-private-").FullName;
        LetIn(_above, Users);
        _path = Path.Combine(_above, "photos");
    }

    /// <summary>The folder goes, with whatever a test left in it.</summary>
    [TearDown]
    public void RemoveTheFolderAbove() => Directory.Delete(_above, recursive: true);

    /// <summary>A new one takes over nothing, and neither does a file made in it.</summary>
    [Test]
    public void ANewFolder_LetsInTheThreeAlone_AndSoDoesAFileInIt()
    {
        PrivateFolder.Make(_path);
        var file = MakeAFile("new.jpg");

        Assert.Multiple(() =>
        {
            Assert.That(WhoMayOpen(new DirectoryInfo(_path).GetAccessControl()), Is.EquivalentTo(TheThree));
            Assert.That(WhoMayOpen(new FileInfo(file).GetAccessControl()), Is.EquivalentTo(TheThree));
        });
    }

    /// <summary>One that was opened to others is closed again, with the files that were in it.</summary>
    [Test]
    public void AFolderOpenedToOthers_IsClosedAgain_WithTheFilesInIt()
    {
        PrivateFolder.Make(_path);
        LetIn(_path, Everybody);
        var file = MakeAFile("old.jpg");
        Assert.That(WhoMayOpen(new FileInfo(file).GetAccessControl()), Does.Contain(Everybody), "it is open at first");

        PrivateFolder.Make(_path);

        Assert.Multiple(() =>
        {
            Assert.That(WhoMayOpen(new DirectoryInfo(_path).GetAccessControl()), Is.EquivalentTo(TheThree));
            Assert.That(WhoMayOpen(new FileInfo(file).GetAccessControl()), Is.EquivalentTo(TheThree));
        });
    }

    /// <summary>A folder made the ordinary way takes over what is above it, until it is made private.</summary>
    [Test]
    public void AnOrdinaryFolder_IsClosed()
    {
        Directory.CreateDirectory(_path);

        PrivateFolder.Make(_path);

        Assert.That(WhoMayOpen(new DirectoryInfo(_path).GetAccessControl()), Is.EquivalentTo(TheThree));
    }

    /// <summary>
    /// A file can have rights of its own, which a closed folder doesn't close. It is named, and left as it is.
    /// </summary>
    [Test]
    public void AFileWithRightsOfItsOwn_IsNamed_AndNotChanged()
    {
        PrivateFolder.Make(_path);
        MakeAFile("closed.jpg");
        var open = MakeAFile("open.jpg");
        File.SetAttributes(open, FileAttributes.Hidden);
        var rights = new FileInfo(open).GetAccessControl();
        rights.AddAccessRule(new FileSystemAccessRule(Users, FileSystemRights.Read, AccessControlType.Allow));
        new FileInfo(open).SetAccessControl(rights);

        var failure = Assert.Catch(() => PrivateFolder.Make(_path));

        Assert.Multiple(() =>
        {
            Assert.That((failure as FolderNotPrivateException)?.Place, Is.EqualTo(open));
            Assert.That(WhoMayOpen(new FileInfo(open).GetAccessControl()), Does.Contain(Users));
        });
    }

    /// <summary>
    /// A junction is refused and named, however its path ends, and the folder it leads to keeps the rights it had.
    /// </summary>
    [TestCase("")]
    [TestCase(@"\")]
    public void ALinkToAnotherFolder_IsNamed_AndThatFolderIsNotChanged(string ending)
    {
        var elsewhere = Directory.CreateDirectory(Path.Combine(_above, "elsewhere"));
        var before = Written(elsewhere);
        Assert.That(WhoMayOpen(elsewhere.GetAccessControl()), Does.Contain(Users), "it is open at first");
        FolderLink.Make(_path, elsewhere.FullName);
        var asked = $"{_path}{ending}";

        var failure = Assert.Catch(() => PrivateFolder.Make(asked));

        Assert.Multiple(() =>
        {
            Assert.That((failure as FolderNotPrivateException)?.Place, Is.EqualTo(asked));
            Assert.That(Written(elsewhere), Is.EqualTo(before));
        });
    }

    /// <summary>The folders above it are made too when they are missing, and those stay ordinary ones.</summary>
    [Test]
    public void TheFoldersAboveIt_StayOrdinary()
    {
        var between = Path.Combine(_above, "Nagwag");

        PrivateFolder.Make(Path.Combine(between, "photos"));

        Assert.Multiple(() =>
        {
            Assert.That(WhoMayOpen(new DirectoryInfo(between).GetAccessControl()), Does.Contain(Users));
            Assert.That(WhoMayOpen(new DirectoryInfo(Path.Combine(between, "photos")).GetAccessControl()),
                Is.EquivalentTo(TheThree));
        });
    }

    /// <summary>
    /// Rights that let in one of the three alone are private. Those that let in or belong to anybody else aren't, nor
    /// are those with no list at all, which Windows takes for everybody.
    /// </summary>
    [TestCase("O:SYD:(A;;FA;;;SY)", false, TestName = "Rights_OfWindowsItself_ArePrivate")]
    [TestCase("O:BAD:(A;;FA;;;BA)", false, TestName = "Rights_OfTheAdministrators_ArePrivate")]
    [TestCase("O:SYD:(D;;FA;;;WD)(A;;FA;;;SY)", false, TestName = "Rights_ThatKeepSomebodyOut_ArePrivate")]
    [TestCase("O:SYD:(A;;FR;;;BU)", true, TestName = "Rights_ToReadForEveryAccount_ArentPrivate")]
    [TestCase("O:WDD:(A;;FA;;;SY)", true, TestName = "Rights_ThatBelongToSomebodyElse_ArentPrivate")]
    [TestCase("O:SYD:NO_ACCESS_CONTROL", true, TestName = "Rights_WithNoListAtAll_ArentPrivate")]
    public void Rights_LetInOthers(string written, bool others)
    {
        var rights = new FileSecurity();
        rights.SetSecurityDescriptorSddlForm(written);

        Assert.That(WindowsRights.LetsInOthers(rights), Is.EqualTo(others));
    }

    /// <summary>A file another chat took away while the folder was looked through lets in nobody.</summary>
    [Test]
    public void AFileThatIsGone_LetsInNobody() =>
        Assert.That(WindowsRights.LetsInOthers(new FileInfo(Path.Combine(_above, "gone.jpg"))), Is.False);

    /// <summary>Who may open this folder, in Windows' own writing.</summary>
    private static string Written(DirectoryInfo folder) =>
        folder.GetAccessControl().GetSecurityDescriptorSddlForm(AccessControlSections.Access);

    /// <summary>Everybody these rights let in, those the folder above handed down too.</summary>
    private static IEnumerable<IdentityReference> WhoMayOpen(FileSystemSecurity rights) =>
        rights.GetAccessRules(includeExplicit: true, includeInherited: true, typeof(SecurityIdentifier))
            .Cast<FileSystemAccessRule>()
            .Where(rule => rule.AccessControlType is AccessControlType.Allow)
            .Select(rule => rule.IdentityReference)
            .Distinct();

    /// <summary>Lets somebody read a folder and all that will be in it.</summary>
    private static void LetIn(string folder, SecurityIdentifier who)
    {
        const InheritanceFlags all = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;
        var rights = new DirectoryInfo(folder).GetAccessControl();
        rights.AddAccessRule(new FileSystemAccessRule(who, FileSystemRights.ReadAndExecute, all, PropagationFlags.None,
            AccessControlType.Allow));
        new DirectoryInfo(folder).SetAccessControl(rights);
    }

    /// <summary>Makes a file in the private folder the ordinary way, and gives its path.</summary>
    private string MakeAFile(string name)
    {
        var file = Path.Combine(_path, name);
        File.WriteAllText(file, "a photo");
        return file;
    }
}
