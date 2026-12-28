namespace Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Limits;

/// <summary>A width not in whole blocks: the pixels asked for, a block's side, and the nearest that are.</summary>
public sealed record WidthNotInBlocksHoles(int Width, int Block, int Below, int Above)
{
    /// <summary>A refused width with the two widths on either side of it.</summary>
    public static WidthNotInBlocksHoles HolesOf(int width, int block)
    {
        int below = width - width % block;
        return new WidthNotInBlocksHoles(width, block, below, below + block);
    }
}
