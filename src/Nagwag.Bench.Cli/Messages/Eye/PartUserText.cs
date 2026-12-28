using System.ComponentModel;

namespace Nagwag.Bench.Cli.Messages.Eye;

/// <summary>
/// What a person calls a part of the Eye, for the parts <see cref="BenchUserText"/> has no name for already.
/// </summary>
public enum PartUserText
{
    [Description("camera")] Camera,

    [Description("picture store")] PictureStore,

    [Description("head")] Head,

    [Description("motor power")] MotorPower,

    [Description("board power")] BoardPower,

    [Description("sonar")] Sonar,

    [Description("infrared lights")] InfraredLights,

    [Description("microphones")] Microphones,

    [Description("link to the siren's board")]
    BoardLink
}
