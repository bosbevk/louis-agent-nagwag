using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Bench.Cli.Tests.Telling.Played;

/// <summary>One photo of a played evening, with what the finder and the model answered about it and when.</summary>
/// <param name="Taken">When it was taken, as "20:10:03.6".</param>
/// <param name="Counted">When the short answer came.</param>
/// <param name="Read">When the full reading came.</param>
/// <param name="People">How many people the short answer counts.</param>
/// <param name="What">What the short answer says is there.</param>
internal sealed record PlayedPhoto(string Taken, string Counted, string Read, int People, string What)
{
    /// <summary>What the finder found.</summary>
    public IReadOnlyList<SpottedBox> Boxes { get; init; } = [];

    /// <summary>Whether the vehicle the full reading lists is really a gate, so the finder has none there.</summary>
    public bool HasAGate { get; init; }

    /// <summary>The vehicles the finder found: one for each that is really there.</summary>
    public IReadOnlyList<SpottedBox> Vehicles =>
        HasAGate ? [] : [.. Others.Select(_ => Found(SpottedKind.Vehicle, 0.8))];

    /// <summary>Everybody the full reading lists, in the model's own form.</summary>
    public IReadOnlyList<string> Persons { get; init; } = [];

    /// <summary>All else it lists, in the same form.</summary>
    public IReadOnlyList<string> Others { get; init; } = [];

    /// <summary>How many people the full reading counts, when that is not how many it lists.</summary>
    public int? ReadPeople { get; init; }

    /// <summary>Whether the camera never gives it.</summary>
    public bool IsLost { get; init; }

    /// <summary>The short answer as the model writes it.</summary>
    public string CountForm => $$"""{"seen":"clear","what":"{{What}}","people":{{People}}}""";

    /// <summary>The full reading as the model writes it.</summary>
    public string StoryForm =>
        $$"""
          {"people":{{ReadPeople ?? Persons.Count}},"writing_to_you":false,"persons":[{{string.Join(',', Persons)}}],
           "others":[{{string.Join(',', Others)}}],"changed":"","cannot_see":""}
          """;

    /// <summary>Somebody as the full reading writes them.</summary>
    /// <param name="does">What they do.</param>
    /// <param name="spot">Where they are.</param>
    /// <param name="clothing">What they wear.</param>
    /// <param name="posture">How they are there.</param>
    /// <param name="like">Their number on the list the model was given; none for somebody else.</param>
    /// <param name="colour">Its colour.</param>
    public static string Somebody(string does, string spot = "middle", string clothing = "jacket",
        string posture = "walking", int? like = null, string colour = "black") =>
        $$"""
          {"kind":"person","match":"{{(like is null ? "somebody_else" : "on_the_list")}}",
           "like":{{like?.ToString() ?? "null"}},"spot":"{{spot}}","posture":"{{posture}}",
           "box":{{BoxAt(spot)}},"does":"{{does}}","holds":"","clothing":"{{clothing}}",
           "colour":"{{colour}}","hat":"none","shoes":"other"}
          """;

    /// <summary>A vehicle as the full reading writes it.</summary>
    public static string Vehicle(string name, string does, string spot = "left", string colour = "white",
        int? like = null) =>
        $$"""
          {"kind":"vehicle","name":"{{name}}","match":"{{(like is null ? "another_one" : "on_the_list")}}",
           "like":{{like?.ToString() ?? "null"}},"spot":"{{spot}}","box":{{BoxAt(spot)}},
           "colour":"{{colour}}","size":"large","does":"{{does}}"}
          """;

    /// <summary>A box of the finder's at this place.</summary>
    public static SpottedBox Found(SpottedKind kind, double score, double left = 0.45) =>
        new(kind, new ViewArea(left, 0.3, 0.1, 0.5), score);

    private static string BoxAt(string spot) => spot switch
    {
        "left" => "[50,300,250,800]",
        "right" => "[750,300,950,800]",
        _ => "[450,300,550,800]"
    };
}
