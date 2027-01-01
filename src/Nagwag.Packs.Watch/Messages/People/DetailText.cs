namespace Nagwag.Packs.Watch.Messages.People;

/// <summary>How a model is asked for somebody's hair, face and age, in the same words in every form.</summary>
internal static class DetailText
{
    /// <summary>A line for each, as it stands in the forms' own texts.</summary>
    public const string Fields = """
        hair: its length and shade, or bald. Under a hat or a hood that hides it, cannot_tell.
        face: cannot_tell unless the face itself is turned to the camera and large enough to see eyes and mouth. Then
        covered_face when a mask or cloth hides it, glasses when they wear those, else bare_face. A hood, a helmet, a
        cap or shadow is no covered face.
        age: how old they look.
        """;
}
