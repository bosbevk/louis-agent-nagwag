using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Holes;

namespace Nagwag.Bench.Cli.Messages;

/// <summary>
/// What the program itself says to the person at the terminal: why it can't open a chat, or which Eye the chat is with.
/// </summary>
public enum BenchUserText
{
    [Description("""
        There is no Anthropic key: the setting Llm:Profiles:anthropic:ApiKey is missing or blank.

        Keep the key in your user secrets, outside the repository. From this folder:
          dotnet user-secrets set "Llm:Profiles:anthropic:ApiKey" "<your key>"
        """)]
    NoModelKey,

    [Description("""
        {Reason}.

        If the Eye didn't answer, start it or open the tunnel to it, and then start this program again.
        The pretend Eye, from the repository's root:
          dotnet run --project src/Nagwag.Devices.Service -- --Device:Area=front-yard
        The tunnel to the Eye on the bench:
          ssh -N -o ExitOnForwardFailure=yes -L 127.0.0.1:5100:127.0.0.1:5100 nagwag-eye@nagwag-eye.local

        If it asks for the hash, first read what the Eye says of its tools, in the lines above.
        Then, from this folder:
          dotnet user-secrets set "McpServers:Servers:eye:Hash" "<the hash>"

        How to do both is in docs/guides/ask-the-eye-from-a-terminal.md.
        """)]
    [Holes(typeof(EyeNotReadyHoles))]
    EyeNotReady,

    [Description("Pretend on this Eye: {Parts}. An order to one of those does nothing real. The Eye is in {State}.")]
    [Holes(typeof(PretendPartsHoles))]
    PretendParts,

    [Description("This Eye says none of its parts is pretend. It is in {State}.")]
    [Holes(typeof(NoPretendPartsHoles))]
    NoPretendParts,

    [Description("Not ok: {Parts}.")]
    [Holes(typeof(PartsNotOkHoles))]
    PartsNotOk,

    [Description("I couldn't read which parts of this Eye are pretend. Don't count its answers as the bench's.")]
    PretendPartsUnread
}
