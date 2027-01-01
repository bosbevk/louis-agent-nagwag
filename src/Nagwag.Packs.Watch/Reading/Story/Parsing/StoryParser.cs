using System.Text.Json;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Marks.Scales;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Comparing;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.People.Postures;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Reading.Story.Going;
using Nagwag.Packs.Watch.Reading.Story.Others;
using static Nagwag.Packs.Watch.Reading.Story.StoryForm;

namespace Nagwag.Packs.Watch.Reading.Story.Parsing;

/// <summary>Reads one answer in the short form, field by field, and keeps all that can be used.</summary>
/// <param name="limits">How much of it is read.</param>
/// <param name="scale">How the model counted places; none when it wasn't asked for any.</param>
internal sealed class StoryParser(StoryLimits limits, PlaceScale? scale)
{
    /// <summary>The most people an answer is believed to count.</summary>
    private const int MostCounted = 30;

    private readonly FormFields _fields = new();
    private readonly List<StoryPerson> _persons = [];
    private readonly List<StoryOther> _others = [];
    private readonly List<SaidMark> _personMarks = [];
    private readonly List<SaidMark> _otherMarks = [];
    private bool _mayBeMore;

    /// <summary>What this answer says; a failure when there is no form in it, or nothing in the form.</summary>
    public StoryReading Read(string answer)
    {
        var (form, isCut) = AnswerJson.Open(answer);
        if (form is null) throw new ReadingFailedException(ReadingFailure.NotTheForm) { Fault = FormFault.NoForm };

        using (form)
        {
            var root = form.RootElement;
            if (isCut) NoteLost(FormFault.CutOff);
            var count = FormFields.FindNumber(root, NameOf(nameof(Answer.People)));
            if (count is < 0 or > MostCounted) count = null;

            ReadEntries(root, nameof(Answer.Persons), ReadPerson, PersonWord.Person.Wire());
            ReadEntries(root, nameof(Answer.Others), ReadOther, OtherKind.Thing.Wire());
            var changed = _fields.FindWords(root, NameOf(nameof(Answer.Changed)), limits.LineLetters) ?? "";
            var cannotSee = _fields.FindWords(root, NameOf(nameof(Answer.CannotSee)), limits.LineLetters) ?? "";

            var opinion = OpinionFields.Read(root, _fields);
            var isWriting = FormFields.IsSaid(root, NameOf(nameof(Answer.WritingToYou)));
            if (count is null && _persons.Count + _others.Count == 0 && !isWriting && changed + cannotSee == "")
            {
                // No count is "can't tell" and never nobody, so it stays a failure, and the log says what stood there.
                throw new ReadingFailedException(isCut ? ReadingFailure.CutShort : ReadingFailure.NotTheForm)
                {
                    Fault = FormFault.NothingInIt,
                    Shape = FormShape.Tell(root)
                };
            }

            return new StoryReading(count, isWriting, _persons, _others, changed, cannotSee)
            {
                Marks = scale is null ? null : MarkCheck.Check([.. _personMarks, .. _otherMarks], scale),
                Opinion = opinion,
                Faults = _fields.Faults,
                MayBeMore = _mayBeMore
            };
        }
    }

    /// <summary>Notes a fault by which something that is there may be missing.</summary>
    private void NoteLost(FormFault fault)
    {
        _fields.Note(fault);
        _mayBeMore = true;
    }

    /// <summary>
    /// Reads each entry of a list as what it says it is, since a small model may put a cat among the people or a man
    /// among the things. A number on the list goes only with an entry that stands in its own.
    /// </summary>
    /// <param name="root">The form.</param>
    /// <param name="list">The list's property.</param>
    /// <param name="read">Reads an entry whose kind isn't one of the other list's.</param>
    /// <param name="otherwise">What an entry of this list is when it doesn't say.</param>
    private void ReadEntries(JsonElement root, string list, Action<JsonElement, bool> read, string otherwise)
    {
        if (!root.TryGetProperty(NameOf(list), out var entries))
        {
            NoteLost(FormFault.PartMissing);
            return;
        }

        // One entry with no list round it is still one.
        JsonElement[] all = entries.ValueKind is JsonValueKind.Array ? [.. entries.EnumerateArray()] : [entries];
        if (all.Length > limits.Entries) NoteLost(FormFault.TooMany);
        foreach (var entry in all.Take(limits.Entries))
        {
            if (entry.ValueKind is JsonValueKind.Null) continue;
            if (entry.ValueKind is not JsonValueKind.Object || !entry.EnumerateObject().Any())
            {
                NoteLost(FormFault.BrokenEntry);
                continue;
            }

            var word = _fields.FindWords(entry, NameOf(nameof(Person.Kind)), limits.FewLetters) ?? otherwise;
            var isPerson = IsA<PersonWord>(word);
            var isMoved = isPerson != IsA<PersonWord>(otherwise) && (isPerson || IsA<OtherKind>(word));
            if (!isMoved) read(entry, true);
            else if (isPerson) ReadPerson(entry, false);
            else ReadOther(entry, false);
        }

        static bool IsA<T>(string word)
            where T : struct, Enum => Enum.GetValues<T>().Any(kind => kind.Wire() == word.ToLowerInvariant());
    }

    private void ReadPerson(JsonElement entry, bool isInItsList)
    {
        var word = _fields.ReadChoice(entry, NameOf(nameof(Person.Kind)), PersonWord.Person);
        var held = _fields.FindWords(entry, NameOf(nameof(Person.Holds)), limits.FewLetters);
        var holds = held is not null && UnknownNames.IsOne(held) ? null : held;
        var looks = new PersonLooks(
            _fields.ReadChoice(entry, NameOf(nameof(Person.Clothing)), ClothingKind.CannotTell),
            _fields.ReadChoice(entry, NameOf(nameof(Person.Colour)), ClothingColour.CannotTell),
            _fields.ReadChoice(entry, NameOf(nameof(Person.Hat)), HatKind.CannotTell),
            _fields.ReadChoice(entry, NameOf(nameof(Person.Shoes)), ShoeKind.CannotTell), CarriedOf(holds));
        var (like, isElse) = ReadMatch(entry, isInItsList);
        var (place, area) = ReadPlace(entry);

        _personMarks.Add(new SaidMark(word.Wire(), place, PersonAt: _persons.Count));
        var person = new DescribedPerson(word, looks, like)
        {
            IsSomebodyElse = isElse,
            Posture = _fields.ReadChoice(entry, NameOf(nameof(Person.Posture)), PersonPosture.CannotTell)
        };
        var does = ReadDoes(entry);
        var details = DetailFields.Read(entry, _fields);
        var isTurnedAway = person.Posture is PersonPosture.Leaving || WayWords.GoesAway(does);
        _persons.Add(new StoryPerson(person, ReadSpot(entry), area, does, holds)
        {
            Details = isTurnedAway ? details.WithoutACover() : details
        });
    }

    private void ReadOther(JsonElement entry, bool isInItsList)
    {
        var name = _fields.FindWords(entry, NameOf(nameof(Other.Name)), limits.FewLetters) ?? "";
        var kind = FixedThings.KindOf(_fields.ReadChoice(entry, NameOf(nameof(Other.Kind)), OtherKind.Thing), name);
        var (like, isElse) = ReadMatch(entry, isInItsList);
        var (place, area) = ReadPlace(entry);
        var other = new StoryOther(kind, name,
            _fields.ReadChoice(entry, NameOf(nameof(Other.Colour)), ClothingColour.CannotTell),
            _fields.ReadChoice(entry, NameOf(nameof(Other.Size)), OtherSize.CannotTell), like, isElse,
            ReadSpot(entry), area, ReadDoes(entry));

        _others.Add(other);
        _otherMarks.Add(new SaidMark(MarkKindOf(other).Wire(), place, name.Length > 0 ? name : kind.Wire(),
            other.Does));
    }

    /// <summary>
    /// The number on the list, and whether it is clearly another one. An answer and a number that don't go together
    /// are a doubt.
    /// </summary>
    private (int? Like, bool IsElse) ReadMatch(JsonElement entry, bool isInItsList)
    {
        // With no list sent, nothing is asked and nothing is missing.
        if (!isInItsList || !entry.TryGetProperty(NameOf(nameof(Person.Match)), out _)) return (null, false);

        var like = FormFields.FindNumber(entry, NameOf(nameof(Person.Like)));
        return _fields.FindChoice<ListMatch>(entry, NameOf(nameof(Person.Match))) switch
        {
            ListMatch.OnTheList => (like, false),
            ListMatch.SomebodyElse => (null, like is null),
            _ => (null, false)
        };
    }

    private StorySpot ReadSpot(JsonElement entry) =>
        _fields.ReadChoice(entry, NameOf(nameof(Person.Spot)), StorySpot.CannotTell);

    private string ReadDoes(JsonElement entry) =>
        WayWords.LeaveOut(_fields.FindWords(entry, NameOf(nameof(Person.Does)), limits.FewLetters) ?? "");

    /// <summary>The box as it was said, and the place on the photo; none when it can't be used.</summary>
    private (SaidPlace Said, ViewArea? Area) ReadPlace(JsonElement entry)
    {
        var edges = FormFields.ReadNumbers(entry, NameOf(nameof(Person.Box)));
        var said = edges.Count == 4
            ? new SaidPlace(edges[0], edges[1], edges[2], edges[3])
            : new SaidPlace(null, null, null, null);
        return (said, scale?.FindPlace(said.Left, said.Top, said.Right, said.Bottom));
    }

    /// <summary>
    /// The form's own choice for what somebody carries, by which they may be known again. What it has no word for is
    /// something else.
    /// </summary>
    public static CarriedThing CarriedOf(string? holds)
    {
        if (holds is null) return CarriedThing.CannotTell;
        if (holds.Length == 0) return CarriedThing.Nothing;

        var words = holds.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        CarriedThing[] named =
            [CarriedThing.Backpack, CarriedThing.Bag, CarriedThing.Box, CarriedThing.Tool, CarriedThing.Sign];
        return named.Where(thing => words.Contains(thing.Wire())).DefaultIfEmpty(CarriedThing.Other).First();
    }

    private static MarkKind MarkKindOf(StoryOther other) => other switch
    {
        { IsAnimal: true } => MarkKind.Animal,
        { Kind: OtherKind.Vehicle } => MarkKind.Vehicle,
        _ => MarkKind.Thing
    };
}
