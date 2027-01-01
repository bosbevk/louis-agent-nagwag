using System.Text.Json;
using Nagwag.Packs.Watch.Reading.Doing.Asking;
using Nagwag.Packs.Watch.Reading.Doing.Choices;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Reading.Story.Parsing;
using static Nagwag.Packs.Watch.Reading.Doing.DoingForm;

namespace Nagwag.Packs.Watch.Reading.Doing.Parsing;

/// <summary>Reads one answer about what is done, field by field, and keeps all that can be used.</summary>
/// <param name="photos">The small photos it was asked about.</param>
/// <param name="limits">How much of it is read.</param>
internal sealed class DoingParser(IReadOnlyList<DoingPhoto> photos, DoingLimits limits)
{
    private readonly FormFields _fields = new();

    /// <summary>What this answer says; a failure when there is no form in it, or nothing in the form.</summary>
    public DoingReading Read(string answer)
    {
        var (form, isCut) = AnswerJson.Open(answer);
        if (form is null) throw Fail(ReadingFailure.NotTheForm, FormFault.NoForm);

        using (form)
        {
            var root = form.RootElement;
            string[] parts =
                [NameOf(nameof(Answer.Steps)), NameOf(nameof(Answer.Now)), NameOf(nameof(Answer.Seen))];
            if (!parts.Any(part => root.TryGetProperty(part, out _)))
                throw Fail(isCut ? ReadingFailure.CutShort : ReadingFailure.NotTheForm, FormFault.NothingInIt);

            if (isCut) _fields.Note(FormFault.CutOff);
            var steps = ReadSteps(root);
            var now = _fields.FindWords(root, NameOf(nameof(Answer.Now)), limits.NowLetters) ?? "";
            var seen = _fields.ReadChoice(root, NameOf(nameof(Answer.Seen)), DoingSeen.CannotTell);
            var opinion = OpinionFields.Read(root, _fields);
            return new DoingReading(steps, now, seen)
            {
                Count = FormFields.FindNumber(root, NameOf(nameof(Answer.People))) is >= 0 and var count ? count : null,
                Persons = ReadPersons(root),
                Opinion = opinion,
                Faults = _fields.Faults
            };
        }
    }

    private static ReadingFailedException Fail(ReadingFailure why, FormFault fault) => new(why) { Fault = fault };

    /// <summary>What a property of the form is called on the wire, as the other forms have it.</summary>
    private static string NameOf(string property) => StoryForm.NameOf(property);

    /// <summary>The first steps, as many as were asked for, without those that can't be used.</summary>
    private List<DoingStep> ReadSteps(JsonElement root)
    {
        if (!root.TryGetProperty(NameOf(nameof(Answer.Steps)), out var entries))
        {
            _fields.Note(FormFault.PartMissing);
            return [];
        }

        // One step with no list round it is still one.
        JsonElement[] all = entries.ValueKind is JsonValueKind.Array ? [.. entries.EnumerateArray()] : [entries];
        if (all.Length > limits.Steps) _fields.Note(FormFault.TooMany);
        var steps = new List<DoingStep>();
        foreach (var entry in all.Take(limits.Steps).Where(entry => entry.ValueKind is not JsonValueKind.Null))
        {
            if (ReadStep(entry) is { } step) steps.Add(step);
        }

        return steps;
    }

    /// <summary>How the first people look. A model may leave them out, which is no fault.</summary>
    private IReadOnlyList<DoingLooks> ReadPersons(JsonElement root) =>
        root.TryGetProperty(NameOf(nameof(Answer.Persons)), out var entries) &&
        entries.ValueKind is JsonValueKind.Array
            ?
            [
                .. entries.EnumerateArray().Where(entry => entry.ValueKind is JsonValueKind.Object)
                    .Take(DoingLimits.MostPersons).Select(entry => new DoingLooks(
                        _fields.ReadChoice(entry, NameOf(nameof(Looks.Spot)), StorySpot.CannotTell),
                        DetailFields.Read(entry, _fields)))
            ]
            : [];

    /// <summary>One step, or none when who did it, what was done or when can't be used.</summary>
    private DoingStep? ReadStep(JsonElement entry)
    {
        if (entry.ValueKind is not JsonValueKind.Object)
        {
            _fields.Note(FormFault.BrokenEntry);
            return null;
        }

        var who = _fields.FindChoice<DoingWho>(entry, NameOf(nameof(Step.Who)));
        var kind = _fields.FindChoice<DoingKind>(entry, NameOf(nameof(Step.Kind)));
        var from = FindPhoto(entry, nameof(Step.From));
        var to = FindPhoto(entry, nameof(Step.To));
        var isInOrder = from <= to;
        if (!isInOrder) _fields.Note(FormFault.BrokenEntry);
        if (who is null || kind is null || !isInOrder) return null;

        var what = _fields.FindWords(entry, NameOf(nameof(Step.What)), limits.WhatLetters) ?? "";
        return new DoingStep(who.Value, kind.Value, from!.Value, to!.Value, what);
    }

    /// <summary>The number of a photo that was sent, or none.</summary>
    private long? FindPhoto(JsonElement entry, string name)
    {
        var number = FormFields.FindNumber(entry, NameOf(name));
        return photos.Any(photo => photo.Number == number) ? number : null;
    }
}
