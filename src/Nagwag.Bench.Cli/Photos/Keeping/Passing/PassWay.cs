namespace Nagwag.Bench.Cli.Photos.Keeping.Passing;

/// <summary>Which way somebody went in one pass, across the picture.</summary>
public enum PassWay
{
    /// <summary>One photo alone, or two people at once, can't say.</summary>
    NotKnown,

    /// <summary>To the left.</summary>
    ToTheLeft,

    /// <summary>To the right.</summary>
    ToTheRight,

    /// <summary>To the left, and then back.</summary>
    LeftAndBack,

    /// <summary>To the right, and then back.</summary>
    RightAndBack,

    /// <summary>Neither left nor right, such as somebody who stood there or came straight on.</summary>
    Neither
}
