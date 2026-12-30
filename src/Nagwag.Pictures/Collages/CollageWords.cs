namespace Nagwag.Pictures.Collages;

/// <summary>The words a collage writes in its bars, beside each photo's number and time.</summary>
/// <param name="WholePhoto">Said over a cell that shows its photo whole.</param>
/// <param name="Empty">Said over a cell that holds no photo.</param>
public sealed record CollageWords(string WholePhoto, string Empty);
