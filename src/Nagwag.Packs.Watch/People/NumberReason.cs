using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.People;

/// <summary>
/// Why somebody in a picture has the number they have, or none yet. The log has it in these words, which say nothing
/// of the person or of what the reader wrote.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum NumberReason
{
    /// <summary>The reader gave it, and nothing speaks against that.</summary>
    [WireName("kept, by the reader's number")]
    Named,

    /// <summary>Of the numbers left over it fits them best, and the person needs no word about that.</summary>
    [WireName("kept, as the best fit")] BestFit,

    /// <summary>The same, and the person has to hear that it may be somebody else.</summary>
    [WireName("kept, in doubt")] InDoubt,

    /// <summary>
    /// The reader said once that they are somebody else, or they fit nobody of the visit once, so they have none yet.
    /// </summary>
    [WireName("waits for a second photo")] Waits,

    /// <summary>It said so in two clear pictures in a row.</summary>
    [WireName("new, somebody else twice")] ElseTwice,

    /// <summary>Everybody of the visit whom they could be is in the picture too.</summary>
    [WireName("new, more people than numbers")]
    MorePeople,

    /// <summary>Their word and their looks are both clearly others than those of anybody they could be.</summary>
    [WireName("new, word and clothes against")]
    WordAndClothes,

    /// <summary>
    /// Nobody is known whom they fit: at the start of a visit at once, and later on in a second picture.
    /// </summary>
    [WireName("new, nobody to be")] NobodyToBe,

    /// <summary>The picture doesn't show whether it is a person or an animal, so they have none.</summary>
    [WireName("may be an animal")] MayBeAnimal
}
