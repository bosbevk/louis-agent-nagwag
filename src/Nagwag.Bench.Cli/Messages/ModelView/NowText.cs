using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Awake.Holes.Notes;
using Nagwag.Bench.Cli.Messages.ModelView.Holes;

namespace Nagwag.Bench.Cli.Messages.ModelView;

/// <summary>What the program writes in an answer of the AI's, in the AI's place.</summary>
public enum NowText
{
    [Description("I can't read the sensors now, so I can't say if anybody is there.")]
    NothingToReadBy,

    [Description("Neither sensor notices anything right now.")]
    NeitherNotices,

    [Description("The radar notices movement {Metres} metres away.")]
    [Holes(typeof(MetresHoles))]
    RadarNotices,

    [Description("The heat sensor notices warmth.")]
    HeatNotices,

    [Description("Yes. {Seen}")]
    [Holes(typeof(SeenNowHoles))]
    YesSeen,

    [Description("They are gone now.")]
    GoneNow,

    [Description("What do you see of {What}?")]
    [Holes(typeof(LookedAtHoles))]
    WhatDoYouSee,

    [Description("whoever or whatever stands out")]
    WhatStandsOut,

    [Description("I also opened what I had noted as {Garments}.")]
    [Holes(typeof(NotedAsHoles))]
    NotedAs,

    [Description("More photos fit that I didn't open: {Count}. Name a day or a time and I'll show others.")]
    [Holes(typeof(MoreFitHoles))]
    MoreFit,

    [Description("I couldn't reach my AI, so I can't answer now.")]
    NotReached,

    [Description("I couldn't reach my AI, so I can't answer now. The watch goes on.")]
    NotReachedWatching,

    [Description("This chat got too long for my AI. Close me and start me again for a new chat.")]
    TooLong
}
