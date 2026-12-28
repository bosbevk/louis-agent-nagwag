using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Messages.AdjustedPicture;
using Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Arguments;
using Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Framing;

namespace Nagwag.Devices.Service.Tools.Adjusting.Reading;

/// <summary>
/// A group of values as a caller sent it, looked at strictly: a name it doesn't know, a value of the wrong kind and a
/// side that is missing each say why, before any of it is read.
/// </summary>
/// <remarks>
/// The MCP package drops a name it doesn't know without a word, ignores letter case inside a group and takes "2.5" for
/// a number, so a caller would get a picture he didn't ask for and never hear of it. Here he does.
/// </remarks>
internal sealed record SentGroup(string Path, Type Type, JsonElement Sent)
{
    /// <summary>The values that were sent, in the schema's order whatever theirs was; null is left out.</summary>
    public IEnumerable<SentValue> Values =>
        ArgumentForm.ValuesOf(Type).Select(FindSent).OfType<SentValue>();

    /// <summary>
    /// Names the first group of the call with half a character in it, which can't be read as text, or nothing. It is
    /// asked before anything else reads the call.
    /// </summary>
    public static string? FindHalfCharacter(IDictionary<string, JsonElement>? sent)
    {
        foreach (var (name, value) in sent ?? new Dictionary<string, JsonElement>())
        {
            try
            {
                JsonSerializer.Serialize(value);
            }
            // It is found out only as it is written again, and told of in either of these.
            catch (Exception half) when (half is JsonException or InvalidOperationException)
            {
                var group = MessageText.Template(AdjustedPictureToolMessage.KindGroup);
                var unreadable = new ValueWrongKindHoles(DiagnosticText.WhatWasSent(name), group,
                    DiagnosticText.WhatWasSent(value.GetRawText()));
                return MessageText.Format(AdjustedPictureToolMessage.ValueWrongKind, unreadable);
            }
        }

        return null;
    }

    /// <summary>The whole call, to be read as this record. No arguments at all are an empty group.</summary>
    public static SentGroup ReadFrom(Type arguments, IDictionary<string, JsonElement>? sent)
    {
        var everything = JsonSerializer.SerializeToElement(sent ?? new Dictionary<string, JsonElement>());
        return new SentGroup(string.Empty, arguments, KeepTheLastOfEachName(everything));
    }

    /// <summary>The group this value is, once it is known to be one.</summary>
    public static SentGroup GroupOf(SentValue value) => new(value.Path, value.Type, value.Sent);

    /// <summary>The value this property of the record was sent as, or none when it was left out.</summary>
    public bool TryFind(string property, [NotNullWhen(true)] out SentValue? value)
    {
        var name = ArgumentForm.NameOf(property);
        value = FindSent(ArgumentForm.ValuesOf(Type).Single(known => known.Name == name));
        return value is not null;
    }

    /// <summary>
    /// Names a name this group doesn't know, its own before those of the groups in it, or nothing. Two unknown names of
    /// one group are taken by the alphabet, so the order they were sent in changes nothing.
    /// </summary>
    public string? FindUnknownName()
    {
        List<SentGroup> level = [this];
        while (level.Count > 0)
        {
            var found = level.Select(group => group.FindOwnUnknownName()).FirstOrDefault(name => name is not null);
            if (found is { } path)
            {
                var unknown = new NameUnknownHoles(DiagnosticText.WhatWasSent(path));
                return MessageText.Format(AdjustedPictureToolMessage.NameUnknown, unknown);
            }

            level = [.. level.SelectMany(group => group.InnerGroups())];
        }

        return null;
    }

    /// <summary>
    /// Why the first of its values, in the schema's order, can't be read, or nothing. A side of a part that was left
    /// out counts as one.
    /// </summary>
    public string? FindWrongValue() =>
        ArgumentForm.ValuesOf(Type).Select(FindMistakeIn).FirstOrDefault(mistake => mistake is not null);

    /// <summary>What is wrong with one value, or with one inside it.</summary>
    private string? FindMistakeIn(JsonPropertyInfo known)
    {
        if (FindSent(known) is not { } value)
            return known.IsRequired ? NameMissingSide(known) : null;

        return value.FindMistake() ?? (value.IsGroup ? GroupOf(value).FindWrongValue() : null);
    }

    /// <summary>Says that a part lacks this side.</summary>
    private string NameMissingSide(JsonPropertyInfo side)
    {
        var missing = new SideMissingHoles(ArgumentForm.PathOf(Path, side.Name));
        return MessageText.Format(AdjustedPictureToolMessage.SideMissing, missing);
    }

    /// <summary>The full name of the first name sent that this group doesn't know, or none.</summary>
    private string? FindOwnUnknownName()
    {
        var known = ArgumentForm.ValuesOf(Type).Select(value => value.Name).ToHashSet(StringComparer.Ordinal);
        var unknown = Sent.EnumerateObject().Select(sent => sent.Name).Where(name => !known.Contains(name))
            .Order(StringComparer.Ordinal).FirstOrDefault();
        return unknown is null ? null : ArgumentForm.PathOf(Path, unknown);
    }

    /// <summary>The groups sent inside this one. A group's value that isn't one has no names to look at.</summary>
    private IEnumerable<SentGroup> InnerGroups() =>
        Values.Where(value => value.IsGroup && value.Sent.ValueKind == JsonValueKind.Object).Select(GroupOf);

    /// <summary>What was sent under this name, or none when it was left out or null.</summary>
    private SentValue? FindSent(JsonPropertyInfo known) =>
        Sent.TryGetProperty(known.Name, out var sent) && sent.ValueKind != JsonValueKind.Null
            ? new SentValue(ArgumentForm.PathOf(Path, known.Name),
                Nullable.GetUnderlyingType(known.PropertyType) ?? known.PropertyType, sent)
            : null;

    /// <summary>
    /// The same values with each name once, its last value kept, as JSON is usually read, so nothing hides behind a
    /// name sent twice.
    /// </summary>
    private static JsonElement KeepTheLastOfEachName(JsonElement sent)
    {
        if (sent.ValueKind != JsonValueKind.Object) return sent;

        var last = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var value in sent.EnumerateObject())
            last[value.Name] = KeepTheLastOfEachName(value.Value);

        return JsonSerializer.SerializeToElement(last);
    }
}
