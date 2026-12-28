using LouisAgent.Core.Config;
using Nagwag.Bench.Cli.Messages;

namespace Nagwag.Bench.Cli.Starting.Models;

/// <summary>
/// Which address a model may be asked at: a whole web address with no user name or password in it, and with a key only
/// over https or on this computer.
/// </summary>
internal static class ModelAddress
{
    /// <summary>
    /// What is wrong with the address of this profile; none when it may be used. One that is left out takes the
    /// provider's own, and is wrong only for a provider that has none.
    /// </summary>
    public static SettingUserText? FindWrong(LlmOptions model)
    {
        var provider = ChatProvider.Of(model.Provider);
        if (model.Endpoint is not { } given)
            return provider?.NeedsAddress == true ? SettingUserText.NoModelAddress : null;

        if (!Uri.TryCreate(given, UriKind.Absolute, out var address) || !IsWeb(address))
            return SettingUserText.ModelAddressUnread;
        if (address.UserInfo.Length > 0) return SettingUserText.ModelAddressWithUser;

        var goesWithKey = model.ApiKey is not null || provider?.NeedsKey(address) == true;
        return goesWithKey && !IsProtected(address) ? SettingUserText.ModelAddressNeedsHttps : null;
    }

    /// <summary>Whether the way there is protected: it is over https, or never leaves this computer.</summary>
    public static bool IsProtected(Uri address) =>
        address.Scheme == Uri.UriSchemeHttps || BenchComposition.IsThisComputer(address);

    /// <summary>Whether this is a web address with a host in it.</summary>
    private static bool IsWeb(Uri address) =>
        (address.Scheme == Uri.UriSchemeHttp || address.Scheme == Uri.UriSchemeHttps) && address.Host.Length > 0;
}
