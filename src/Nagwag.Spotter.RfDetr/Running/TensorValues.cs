namespace Nagwag.Spotter.RfDetr.Running;

/// <summary>A tensor's shape and its numbers, copied out of Intel's memory into our own.</summary>
internal sealed record TensorValues(long[] Shape, float[] Numbers);
