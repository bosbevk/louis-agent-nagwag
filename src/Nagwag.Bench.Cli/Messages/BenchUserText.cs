using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Holes;

namespace Nagwag.Bench.Cli.Messages;

/// <summary>What the program itself says to the person at the terminal, when it can't open a chat.</summary>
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

        More about both is in docs/projects/Nagwag.Bench.Cli.md.
        """)]
    [Holes(typeof(EyeNotReadyHoles))]
    EyeNotReady
}
