using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Servers;

namespace Nagwag.Bench.Cli.Messages.Servers;

/// <summary>
/// What the program says when a model that runs on this computer isn't ready, and how to start it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum ServerUserText
{
    [Description("""
        The model {Model} isn't running: nothing answers at {Address} on this computer.

        Start it in a window of its own, wait until it is loaded, and then start me again:
          {Command}
        """)]
    [Holes(typeof(ModelServerSilentHoles))]
    ModelServerSilent,

    [Description("""
        The server at {Address} runs {Running}, and these settings ask for {Model}.

        Stop that server, start the right one in a window of its own, wait until it is loaded, and then start me again:
          {Command}
        """)]
    [Holes(typeof(ModelServerRunsAnotherHoles))]
    ModelServerRunsAnother,

    [Description("""
        Something answers at {Address}, but it doesn't say that it runs {Model}. It may still be loading.

        Try again in a minute. If it stays so, stop what runs there and start this in a window of its own:
          {Command}
        """)]
    [Holes(typeof(ModelServerSilentHoles))]
    ModelServerUnread
}
