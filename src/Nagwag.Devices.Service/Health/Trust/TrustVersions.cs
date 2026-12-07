using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Service.Health.Trust;

/// <summary>
/// Each part's trust as last looked at, and a version that rises each time that trust changes, so a reader can tell
/// whether it changed between two looks. It holds no lock, and only the register calls it, under its own.
/// </summary>
internal sealed class TrustVersions
{
    private readonly Func<DevicePart, bool> _isTrusted;
    private readonly Dictionary<DevicePart, (bool Trusted, long Version)> _trust = [];

    /// <summary>Versions for every part, each starting from its trust now, as this answers it.</summary>
    public TrustVersions(Func<DevicePart, bool> isTrusted)
    {
        _isTrusted = isTrusted;
        foreach (var part in Enum.GetValues<DevicePart>())
            _trust[part] = (isTrusted(part), 0);
    }

    /// <summary>Looks at every part's trust again, and moves the version of each part whose trust changed.</summary>
    public void Follow()
    {
        foreach (var (part, (trusted, version)) in _trust.ToArray())
        {
            if (_isTrusted(part) != trusted)
                _trust[part] = (!trusted, version + 1);
        }
    }

    /// <summary>The version of this part's trust now.</summary>
    public long VersionOf(DevicePart part) => _trust[part].Version;
}
