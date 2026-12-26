using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;

namespace Nagwag.Storage.Closing;

/// <summary>Who may open a private folder on Windows, and whether a folder or a file lets in anybody else.</summary>
[SupportedOSPlatform("windows")]
internal static class WindowsRights
{
    /// <summary>The person running the program, Windows itself, and the computer's administrators.</summary>
    private static IdentityReference[] TheThree
    {
        get
        {
            using var person = WindowsIdentity.GetCurrent();
            return
            [
                person.User!,
                new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
                new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null)
            ];
        }
    }

    /// <summary>The rights of a private folder, which the files made in it take over.</summary>
    public static DirectorySecurity OfAPrivateFolder()
    {
        const InheritanceFlags all = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;
        var rights = new DirectorySecurity();
        // Nothing the folder above hands down counts here.
        rights.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        foreach (var who in TheThree)
            rights.AddAccessRule(new FileSystemAccessRule(who, FileSystemRights.FullControl, all, PropagationFlags.None,
                AccessControlType.Allow));
        return rights;
    }

    /// <summary>
    /// Whether this file lets in anybody but the three. One that is gone by now lets in nobody, and one whose rights
    /// can't be read is taken for open.
    /// </summary>
    public static bool LetsInOthers(FileInfo file)
    {
        try
        {
            return LetsInOthers(file.GetAccessControl());
        }
        catch (FileNotFoundException)
        {
            return false;
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return true;
        }
    }

    /// <summary>
    /// Whether these rights let in anybody but the three, or belong to anybody else, who could then let in anybody.
    /// </summary>
    public static bool LetsInOthers(FileSystemSecurity rights)
    {
        var three = TheThree;
        if (!three.Contains(rights.GetOwner(typeof(SecurityIdentifier)))) return true;

        return rights.GetAccessRules(includeExplicit: true, includeInherited: true, typeof(SecurityIdentifier))
            .Cast<FileSystemAccessRule>()
            .Any(rule => rule.AccessControlType is AccessControlType.Allow && !three.Contains(rule.IdentityReference));
    }
}
