using LouisAgent.Choices;
using LouisAgent.Core.Mcp;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Cli;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Tools;

namespace Nagwag.Bench.Testing.Chat;

/// <summary>One call to the Eye as the model makes it: the tool, and what the tool is given.</summary>
public sealed record EyeCall(DeviceTool Tool, Dictionary<string, object?>? Arguments = null)
{
    /// <summary>What a turn's angle is called.</summary>
    private const string Degrees = "degrees";

    /// <summary>What the radar and the heat sensor notice.</summary>
    public static EyeCall Presence { get; } = new(DeviceTool.MotionGetPresence);

    /// <summary>The warm places in view.</summary>
    public static EyeCall WarmPlaces { get; } = new(DeviceTool.ThermalGetHotspots);

    /// <summary>A picture, which says where the camera faces.</summary>
    public static EyeCall Picture { get; } = new(DeviceTool.CameraCaptureFrame);

    /// <summary>A turn to this pan angle.</summary>
    public static EyeCall Pan(int degrees) => Turn(DeviceTool.CameraSetPan, degrees);

    /// <summary>A turn to this tilt angle.</summary>
    public static EyeCall Tilt(int degrees) => Turn(DeviceTool.CameraSetTilt, degrees);

    /// <summary>These words, said aloud.</summary>
    public static EyeCall Speak(string text)
    {
        var words = new Dictionary<string, object?> { ["text"] = text };
        return new EyeCall(DeviceTool.AudioSpeak, words);
    }

    /// <summary>
    /// The call as the model writes it, under the name it knows the tool by. It has no id: the scripted model gives it
    /// one.
    /// </summary>
    public FunctionCallContent Written() =>
        new("", ServerToolName.Of(BenchComposition.Toolsets.Single(), Tool.Wire()), Arguments);

    /// <summary>
    /// Where a camera that faces here ends when the Eye does this call; none when the call turns nothing.
    /// </summary>
    public AimAngles? TurnFrom(AimAngles facing) => (Tool, Arguments?.GetValueOrDefault(Degrees)) switch
    {
        (DeviceTool.CameraSetPan, int pan) => facing with { PanDegrees = pan },
        (DeviceTool.CameraSetTilt, int tilt) => facing with { TiltDegrees = tilt },
        _ => null
    };

    /// <summary>A turn of one axis to this angle.</summary>
    private static EyeCall Turn(DeviceTool tool, int degrees)
    {
        var angle = new Dictionary<string, object?> { [Degrees] = degrees };
        return new EyeCall(tool, angle);
    }
}
