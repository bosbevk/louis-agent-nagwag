namespace Nagwag.Bench.Testing.Pictures.Leaks;

/// <summary>What of a photo a request may hold that a model without eyes for it is never to get.</summary>
public enum PhotoLeak
{
    /// <summary>Content that is no text, no tool call and no tool's answer.</summary>
    OtherContent,

    /// <summary>A picture written as an address of its own, <c>data:image</c>.</summary>
    DataAddress,

    /// <summary>A stretch of the photo's own bytes, or the start of any picture, as base64.</summary>
    PictureBytes,

    /// <summary>An address on the Eye.</summary>
    EyeAddress,

    /// <summary>The name of a folder photos are in.</summary>
    Folder,

    /// <summary>The name of a photo's file.</summary>
    FileName,

    /// <summary>A drawing that holds more than shapes and words, or that can't be read.</summary>
    Drawing
}
