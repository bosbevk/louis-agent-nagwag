using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Events.Holes;

namespace Nagwag.Devices.Service.Messages.Events;

/// <summary>
/// What the event ledger logs: each event the camera opens, and an input from the event flow that doesn't match what
/// the camera knows.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum EventLedgerMessage
{
    [Description("The camera opened event {EventId} in {State}, noticed by {NoticedBy}.")]
    [Holes(typeof(EventOpenedHoles))]
    EventOpened,

    [Description("""
        An outcome came for event {EventId}, which this camera never made, so nothing changed: a correlation problem.
        """)]
    [Holes(typeof(UnknownEventHoles))]
    UnknownEvent,

    [Description("""
        An outcome for event {EventId} named the area {Area}, but the event was made in {EventArea}, so nothing
        changed: a correlation problem.
        """)]
    [Holes(typeof(OtherAreaHoles))]
    OtherArea,

    [Description("""
        A Confirmed came for event {EventId} with no Accepted before it, an invalid sequence, so it was not written.
        """)]
    [Holes(typeof(ConfirmedBeforeAcceptedHoles))]
    ConfirmedBeforeAccepted,

    [Description("""
        A clear came for request {RequestId}, which this camera hadn't heard of; the request is closed, so it can't
        open later.
        """)]
    [Holes(typeof(UnknownRequestHoles))]
    UnknownRequest
}
