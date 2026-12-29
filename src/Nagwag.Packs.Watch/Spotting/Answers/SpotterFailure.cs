namespace Nagwag.Packs.Watch.Spotting.Answers;

/// <summary>Why the spotter couldn't look at a photo.</summary>
public enum SpotterFailure
{
    /// <summary>It was still looking at another photo.</summary>
    Busy,

    /// <summary>The look ran over its time.</summary>
    TooSlow,

    /// <summary>A look has run so long over its time that it may never end.</summary>
    Stuck,

    /// <summary>The look threw.</summary>
    Failed
}
