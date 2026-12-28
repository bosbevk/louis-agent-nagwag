namespace Nagwag.Pictures.Opening;

/// <summary>A refusal carries only its reason, never words taken from the JPEG.</summary>
public sealed class PictureRefusedException(PictureFault fault) : Exception
{
    public PictureFault Fault { get; } = fault;
}
