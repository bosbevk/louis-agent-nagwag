namespace Nagwag.Bench.Testing.Photos;

/// <summary>A photo a viewer was given: where its file was, and what stood in it then.</summary>
public sealed record ViewedPhoto(string Path, byte[] Jpeg);
