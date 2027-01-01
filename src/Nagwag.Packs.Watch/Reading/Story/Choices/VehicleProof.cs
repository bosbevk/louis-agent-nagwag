namespace Nagwag.Packs.Watch.Reading.Story.Choices;

/// <summary>What bears out that something a model calls a vehicle is one.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum VehicleProof
{
    /// <summary>Nothing looks for vehicles, so there is only the model's word.</summary>
    NoneLooks,

    /// <summary>What looks for vehicles gave no answer about this picture.</summary>
    NotLooked,

    /// <summary>It found one there too.</summary>
    Found
}
