using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Messages.AdjustedPicture;
using Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Arguments;

namespace Nagwag.Devices.Service.Tools.Adjusting.Reading;

/// <summary>One value a caller sent: its full name, the type it is read as, and what was sent.</summary>
internal sealed record SentValue(string Path, Type Type, JsonElement Sent)
{
    /// <summary>What stands between two choices in one refusal.</summary>
    private const string ChoiceSeparator = ", ";

    /// <summary>Whether this is a group of values of its own.</summary>
    public bool IsGroup => Kind == AdjustedPictureToolMessage.KindGroup;

    /// <summary>The kind of value it has to be.</summary>
    private AdjustedPictureToolMessage Kind =>
        Type switch
        {
            _ when Type == typeof(double) => AdjustedPictureToolMessage.KindNumber,
            _ when Type == typeof(int) => AdjustedPictureToolMessage.KindWholeNumber,
            { IsEnum: true } => AdjustedPictureToolMessage.KindText,
            _ => AdjustedPictureToolMessage.KindGroup
        };

    /// <summary>The words of this type's choices, as a refusal lists them.</summary>
    public static string ListChoicesOf(Type choice) =>
        string.Join(ChoiceSeparator, ArgumentForm.ChoicesOf(choice));

    /// <summary>
    /// Why it can't be read, its kind before its choice, or nothing. A group's own values aren't looked at.
    /// </summary>
    public string? FindMistake()
    {
        if (!IsOfItsKind())
        {
            var wrongKind = new ValueWrongKindHoles(Path, MessageText.Template(Kind), WriteSent());
            return MessageText.Format(AdjustedPictureToolMessage.ValueWrongKind, wrongKind);
        }

        if (!Type.IsEnum || ArgumentForm.ChoicesOf(Type).Contains(Sent.GetString()!, StringComparer.Ordinal))
            return null;

        var unknown = new ChoiceUnknownHoles(Path, WriteSent(), ListChoicesOf(Type));
        return MessageText.Format(AdjustedPictureToolMessage.ChoiceUnknown, unknown);
    }

    /// <summary>Whether what was sent is the kind it has to be. A number written as a text is a text.</summary>
    private bool IsOfItsKind() =>
        Kind switch
        {
            AdjustedPictureToolMessage.KindNumber => Sent.ValueKind == JsonValueKind.Number,
            AdjustedPictureToolMessage.KindWholeNumber =>
                Sent.ValueKind == JsonValueKind.Number && Sent.TryGetInt32(out _),
            AdjustedPictureToolMessage.KindText => Sent.ValueKind == JsonValueKind.String,
            _ => Sent.ValueKind == JsonValueKind.Object
        };

    /// <summary>What was sent, as its sender may read it again.</summary>
    private string WriteSent() =>
        DiagnosticText.WhatWasSent(Sent.ValueKind == JsonValueKind.String ? Sent.GetString()! : Sent.GetRawText());
}
