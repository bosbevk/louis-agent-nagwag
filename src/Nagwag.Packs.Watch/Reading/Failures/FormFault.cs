using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Reading.Failures;

/// <summary>
/// What was wrong with a form a model filled in, in a fixed word for the log. It never holds anything the model said.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum FormFault
{
    /// <summary>There is no form in the answer.</summary>
    [WireName("no_form")] NoForm,

    /// <summary>There is one, and nothing in it can be used.</summary>
    [WireName("nothing_in_it")] NothingInIt,

    /// <summary>The answer broke off, so more may be there than it says.</summary>
    [WireName("cut_off")] CutOff,

    /// <summary>A part of it is missing, or isn't of its kind.</summary>
    [WireName("part_missing")] PartMissing,

    /// <summary>A word isn't one of the form's choices.</summary>
    [WireName("word_not_on_the_list")] WordNotOnTheList,

    /// <summary>A line is longer than there is room for, and was cut.</summary>
    [WireName("line_too_long")] LineTooLong,

    /// <summary>An entry of a list can't be read at all.</summary>
    [WireName("broken_entry")] BrokenEntry,

    /// <summary>It lists more than are read.</summary>
    [WireName("too_many")] TooMany
}
