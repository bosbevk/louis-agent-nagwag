using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Movements.Waking.Words;

/// <summary>One thing the person is told once the AI was to be woken: its words, or why there are none.</summary>
/// <param name="MovementAt">When the movement began that it is about, in UTC.</param>
/// <param name="Said">The AI's own words, cleaned and cut to their bound; none when the program speaks.</param>
/// <param name="Why">Why nobody can say what moved; none when that is known.</param>
/// <param name="EyeSaid">What the Eye said when it refused a photo, cleaned; none when it didn't.</param>
/// <param name="HasPhoto">Whether the photo it speaks of can be opened, so the person is offered it.</param>
/// <param name="LooksAgainAt">When a full hour has room again, in UTC; none for any other reason.</param>
/// <param name="Sees">
/// The people in the photo, when the AI had no word for them and the program tells of them itself; none otherwise.
/// </param>
/// <param name="Names">What those people are called, as far as they have a name; none otherwise.</param>
public sealed record AwakeNews(DateTimeOffset MovementAt, string? Said, NoLook? Why, string? EyeSaid = null,
    bool HasPhoto = false, DateTimeOffset? LooksAgainAt = null, PeopleSeen? Sees = null,
    IReadOnlyList<SeenPerson>? Names = null);
