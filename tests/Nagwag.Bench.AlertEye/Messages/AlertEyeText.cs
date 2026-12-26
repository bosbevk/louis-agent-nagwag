using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.AlertEye.Messages.Holes;

namespace Nagwag.Bench.AlertEye.Messages;

/// <summary>What the pretend Eye in an alert says to the person who started it.</summary>
public enum AlertEyeText
{
    [Description("""
        Starting a pretend Eye with an alert on. All of it is pretend: the camera, the head, the sensors, the lights and
        the speaker, and the person it notices. No siren exists here, so nothing sounds and nobody is called.
        """)]
    Starting,

    [Description("""
        Ready, facing pan {Pan}, tilt {Tilt}. It takes a picture, turns and speaks, until you press Ctrl+C here.
        Each order its head gets is written below.
        """)]
    [Holes(typeof(ReadyHoles))]
    Ready,

    [Description("Order {Number} to the head: pan {Pan}, tilt {Tilt}.")]
    [Holes(typeof(OrderHoles))]
    Order,

    [Description("You stopped the pretend Eye. Orders its head got: {Orders}.")]
    [Holes(typeof(StoppedHoles))]
    Stopped,

    [Description("""
        The pretend Eye left its alert by itself. It is in the state {State} now, where it no longer takes
        every order, so it stops. Orders its head got: {Orders}.
        """)]
    [Holes(typeof(LeftAlertHoles))]
    LeftAlert
}
