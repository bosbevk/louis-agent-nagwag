namespace Nagwag.Bench.Cli.ModelView.Claims.Finding;

/// <summary>What an answer may say only after a tool told it in the same turn.</summary>
internal enum ClaimKind
{
    /// <summary>Who or what is at the Eye now, which the sensors tell.</summary>
    Now,

    /// <summary>How the Eye is, such as its heat or its camera, which it tells itself.</summary>
    Health,

    /// <summary>What was or wasn't there earlier, which the kept events tell.</summary>
    Record,

    /// <summary>What a photo shows from close by, which only the model that looks at it tells.</summary>
    Photo
}
