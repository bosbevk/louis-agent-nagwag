using LouisAgent.Choices;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Outside;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Reading.Asking;

/// <summary>
/// The form a model answers one question in. It may still send anything, so every rule of the form is looked at here.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
internal static class AnswerForm
{
    /// <summary>
    /// The form as a model is asked for it: every part of it, also the one that an answer is still read without.
    /// </summary>
    public static ChatResponseFormat Format { get; } = ChatResponseFormat.ForJsonSchema(
        AIJsonUtilities.CreateJsonSchema(typeof(PictureAnswer), serializerOptions: FormWire.Options,
            inferenceOptions: new AIJsonSchemaCreateOptions
            {
                IncludeSchemaKeyword = true,
                TransformOptions = new AIJsonSchemaTransformOptions { RequireAllProperties = true }
            }),
        nameof(PictureAnswer));

    /// <summary>
    /// The answer in these words, cleaned for a screen and with nothing of origin. What isn't the form, says nothing,
    /// or says more than one line has room for is a failure and never read in part.
    /// </summary>
    public static PictureAnswer Read(string said, ReadingLimits limits)
    {
        var form = FormWire.Parse<PictureAnswer>(said, (nameof(PictureAnswer.Sure), answer => answer.Sure.Wire()),
            (nameof(PictureAnswer.People), answer => answer.People.Wire()));
        if (form is null || OutsideWords.CountLetters(form.Answer) > limits.Held.Letters)
            throw new ReadingFailedException(ReadingFailure.NotTheForm);

        var clean = OriginWords.TakeOut(OutsideWords.Clean(form.Answer, limits.Held.Letters)).Trim();
        return clean.Length > 0
            ? form with { Answer = clean }
            : throw new ReadingFailedException(ReadingFailure.NotTheForm);
    }
}
