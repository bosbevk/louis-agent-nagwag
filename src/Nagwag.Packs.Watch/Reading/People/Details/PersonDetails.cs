namespace Nagwag.Packs.Watch.Reading.People.Details;

/// <summary>
/// What more a look says of somebody, in fixed choices. Nobody is known again by it, and it has no word for origin or
/// skin.
/// </summary>
/// <param name="Hair">Their hair.</param>
/// <param name="Face">What is on their face.</param>
/// <param name="Age">How old they look.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record PersonDetails(HairKind Hair, FaceKind Face, AgeKind Age)
{
    /// <summary>None of it was seen.</summary>
    public static PersonDetails NotSeen { get; } = new(HairKind.CannotTell, FaceKind.CannotTell, AgeKind.CannotTell);

    /// <summary>These, where a face that was called covered can't be told, since too little bears it out.</summary>
    public PersonDetails WithoutACover() =>
        Face is FaceKind.CoveredFace ? this with { Face = FaceKind.CannotTell } : this;

    /// <summary>These, with what they can't tell as it was before.</summary>
    public PersonDetails FillFrom(PersonDetails before) => new(
        Hair is HairKind.CannotTell ? before.Hair : Hair,
        Face is FaceKind.CannotTell ? before.Face : Face,
        Age is AgeKind.CannotTell ? before.Age : Age);
}
