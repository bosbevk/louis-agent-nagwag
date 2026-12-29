namespace Nagwag.Bench.Checks.Looking.Cases;

/// <summary>What a case asks the model.</summary>
public enum LookKind
{
    /// <summary>Whether the person in a photo is the one known from the first photo, a call for each photo.</summary>
    Same,

    /// <summary>How many people there are, one call with all the case's photos.</summary>
    Count,

    /// <summary>Who does what, in order, one call with all the case's photos.</summary>
    Doing
}
