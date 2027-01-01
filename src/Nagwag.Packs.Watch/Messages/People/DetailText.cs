namespace Nagwag.Packs.Watch.Messages.People;

/// <summary>How a model is asked for somebody's hair, face and age, in the same words in every form.</summary>
internal static class DetailText
{
    /// <summary>A line for each, as it stands in the forms' own texts.</summary>
    public const string Fields = """
        hair: its length and shade, or bald. Under a hat or a hood that hides it, cannot_tell.
        face: covered_face when a mask or a cloth hides it, glasses when they wear those, otherwise bare_face. A helmet
        or a cap is no covered face.
        age: how old they look.
        """;
}
