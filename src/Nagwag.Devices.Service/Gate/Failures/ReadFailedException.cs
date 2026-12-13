using LouisAgent.Abstractions.Messages;
using ModelContextProtocol;
using Nagwag.Devices.Service.Messages.Reads;

namespace Nagwag.Devices.Service.Gate.Failures;

/// <summary>
/// A read's failure as it leaves the device: one fixed message the caller reads, and nothing of the failure itself,
/// neither its words nor the exception, which the device keeps in its own log.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public sealed class ReadFailedException() : McpException(MessageText.Template(ReadToolMessage.ReadFailed));
