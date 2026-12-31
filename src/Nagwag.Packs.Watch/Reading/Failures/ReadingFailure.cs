namespace Nagwag.Packs.Watch.Reading.Failures;

/// <summary>Why pictures were not read. None of these says anything of what the pictures show.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum ReadingFailure
{
    /// <summary>A picture, or all of them together, is larger than may be sent, so nothing was sent.</summary>
    TooBig,

    /// <summary>The model took longer than it may.</summary>
    TimedOut,

    /// <summary>The model wouldn't read them.</summary>
    Refused,

    /// <summary>The answer ran out of room before its end.</summary>
    CutShort,

    /// <summary>What came back isn't the form that was asked for, filled in as it should be.</summary>
    NotTheForm,

    /// <summary>The model couldn't be reached, or broke off.</summary>
    ModelFailed,

    /// <summary>The model's provider doesn't take a request made this way.</summary>
    BadRequest,

    /// <summary>The balance is used up, or a spending limit is reached, so it takes no request for now.</summary>
    NoCredit,

    /// <summary>
    /// A spending limit of the program it runs in, as an eval's, stopped the request before the provider saw it.
    /// </summary>
    BudgetReached
}
