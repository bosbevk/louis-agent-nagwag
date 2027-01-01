using System.ComponentModel;

namespace Nagwag.Bench.Cli.Messages.ModelView;

/// <summary>What the person reads when the AI said who is there now and nothing could tell it.</summary>
public enum NowText
{
    [Description("I can't read the sensors now, so I can't say if anybody is there.")]
    NothingToReadBy
}
