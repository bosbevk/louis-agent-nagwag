using System.Text.Json;
using System.Text.Json.Nodes;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Service.Tools.Adjusting;
using Nagwag.Devices.Service.Tools.Adjusting.Reading;

namespace Nagwag.Devices.Service.Tests.Tools.Adjusting;

/// <summary>
/// The schema a caller is shown and the reader know the same names, the same words and the same nulls, so a call the
/// schema allows is never refused for its shape, nor one it forbids let through.
/// </summary>
public class AdjustedPictureSchemaTests
{
    /// <summary>Every name there is, in the schema's order, with a value the reader takes there.</summary>
    private static readonly (string Path, string Value)[] Names =
    [
        ("focus", """{"mode":"held"}"""),
        ("focus.mode", "\"automatic\""),
        ("focus.range", "\"full\""),
        ("focus.speed", "\"fast\""),
        ("focus.window", Part),
        ("focus.window.left", "0"),
        ("focus.window.top", "0"),
        ("focus.window.width", "1"),
        ("focus.window.height", "1"),
        ("focus.lens_dioptres", "2"),
        ("picture", "{}"),
        ("picture.area", Part),
        ("picture.area.left", "0"),
        ("picture.area.top", "0"),
        ("picture.area.width", "1"),
        ("picture.area.height", "1"),
        ("picture.width", "800"),
        ("light", "{}"),
        ("light.ev", "1"),
        ("finish", "{}"),
        ("finish.sharpness", "2")
    ];

    private const string Part = """{"left":0,"top":0,"width":1,"height":1}""";

    /// <summary>The names that must be there once their group is.</summary>
    private static readonly string[] Needed =
    [
        "focus.mode", "focus.window.left", "focus.window.top", "focus.window.width", "focus.window.height",
        "picture.area.left", "picture.area.top", "picture.area.width", "picture.area.height"
    ];

    /// <summary>The schema and the reader each know exactly these names, and each has words of its own.</summary>
    [Test]
    public void TheSchemaAndTheReader_KnowTheSameNames()
    {
        var shown = ValuesIn(Schema(), string.Empty).ToList();
        var read = NamesReadIn(typeof(AdjustedPictureArguments), string.Empty);

        Assert.That(shown.Select(value => value.Path), Is.EqualTo(Names.Select(name => name.Path)));
        Assert.That(read, Is.EqualTo(Names.Select(name => name.Path)));
        Assert.That(shown.Where(value => string.IsNullOrWhiteSpace((string?)value.Schema["description"]))
            .Select(value => value.Path), Is.Empty, "without a description");
    }

    /// <summary>The whole call and every group in it allow no name but their own.</summary>
    [Test]
    public void EveryGroupOfTheSchema_AllowsNoOtherName()
    {
        var groups = ValuesIn(Schema(), string.Empty).Where(value => value.Schema["properties"] is not null)
            .Append((Path: "the call", Schema: Schema())).ToList();

        Assert.That(groups.Select(group => group.Path), Is.EqualTo(new[]
            { "focus", "focus.window", "picture", "picture.area", "light", "finish", "the call" }));
        Assert.That(groups.Where(group => group.Schema["additionalProperties"]?.GetValueKind() != JsonValueKind.False)
            .Select(group => group.Path), Is.Empty);
    }

    /// <summary>
    /// Where the schema allows null the reader takes it as left out, and where it needs a value the reader refuses it
    /// null or missing.
    /// </summary>
    [Test]
    public void TheSchemaAndTheReader_AgreeOnNull()
    {
        var shown = ValuesIn(Schema(), string.Empty).ToList();

        Assert.Multiple(() =>
        {
            foreach (var (path, schema) in shown)
            {
                var needed = Needed.Contains(path);
                Assert.That(AllowsNull(schema), Is.EqualTo(!needed), $"the schema, {path}");
                Assert.That(IsTaken(CallWith(path, "null")), Is.EqualTo(!needed), $"the reader, {path}");
            }

            Assert.That(RequiredIn(Schema(), string.Empty), Is.EquivalentTo(Needed));
        });
    }

    /// <summary>Every word the schema lists for a choice is taken, and it lists the ones there are.</summary>
    [TestCase("focus.mode", "held", "automatic", "at_distance")]
    [TestCase("focus.range", "normal", "macro", "full")]
    [TestCase("focus.speed", "normal", "fast")]
    public void EveryWordTheSchemaLists_IsTaken(string path, params string[] words)
    {
        var schema = ValuesIn(Schema(), string.Empty).Single(value => value.Path == path).Schema;
        var listed = schema["enum"]!.AsArray().Where(word => word is not null).Select(word => (string)word!).ToList();

        Assert.That(listed, Is.EqualTo(words));
        Assert.That(listed.Where(word => !IsTaken(CallWith(path, $"\"{word}\""))), Is.Empty);
    }

    /// <summary>Each name's own value is taken, so a null refused above is refused for being null.</summary>
    [Test]
    public void EveryName_TakesAValueOfItsOwn() =>
        Assert.That(Names.Where(name => !IsTaken(CallWith(name.Path, name.Value))).Select(name => name.Path), Is.Empty);

    /// <summary>The schema, as a caller is shown it.</summary>
    private static JsonNode Schema() =>
        JsonSerializer.SerializeToNode(ArgumentForm.CreateSchemaOf<AdjustedPictureArguments>())!;

    /// <summary>Every value this schema shows, a group before what is in it.</summary>
    private static IEnumerable<(string Path, JsonNode Schema)> ValuesIn(JsonNode schema, string path)
    {
        foreach (var (name, value) in schema["properties"]?.AsObject() ?? [])
        {
            var inner = path.Length == 0 ? name : $"{path}.{name}";
            yield return (inner, value!);
            foreach (var deeper in ValuesIn(value!, inner)) yield return deeper;
        }
    }

    /// <summary>Every name the reader knows, found by asking it, group by group.</summary>
    private static IEnumerable<string> NamesReadIn(Type group, string path)
    {
        foreach (var known in ArgumentForm.ValuesOf(group))
        {
            var inner = path.Length == 0 ? known.Name : $"{path}.{known.Name}";
            yield return inner;
            var type = Nullable.GetUnderlyingType(known.PropertyType) ?? known.PropertyType;
            if (type.IsEnum || type.IsPrimitive) continue;
            foreach (var deeper in NamesReadIn(type, inner)) yield return deeper;
        }
    }

    /// <summary>Every name this schema says must be there.</summary>
    private static IEnumerable<string> RequiredIn(JsonNode schema, string path)
    {
        var own = (schema["required"]?.AsArray() ?? []).Select(name => path.Length == 0 ? $"{name}" : $"{path}.{name}");
        return own.Concat(ValuesIn(schema, path).SelectMany(value =>
            (value.Schema["required"]?.AsArray() ?? []).Select(name => $"{value.Path}.{name}")));
    }

    /// <summary>Whether null may stand here.</summary>
    private static bool AllowsNull(JsonNode schema)
    {
        var type = schema["type"];
        var types = type is JsonArray several ? several.Select(one => (string)one!) : [(string?)type ?? string.Empty];
        return types.Contains("null") || (schema["enum"]?.AsArray().Any(word => word is null) ?? false);
    }

    /// <summary>Whether the reader takes this call.</summary>
    private static bool IsTaken(JsonObject call) =>
        AdjustedPictureReader.TryRead(call.Deserialize<Dictionary<string, JsonElement>>(), PictureLimits.Provisional,
            out _, out _);

    /// <summary>A call with this value at this name, and beside it only what it can't be sent without.</summary>
    private static JsonObject CallWith(string path, string value)
    {
        var call = new JsonObject();
        var names = path.Split('.');
        var group = call;
        for (var depth = 0; depth < names.Length - 1; depth++)
        {
            var inner = GroupFor(names, depth, value);
            group[names[depth]] = inner;
            group = inner;
        }

        group[names[^1]] = JsonNode.Parse(value);
        return call;
    }

    /// <summary>The group at this depth, with what it has to hold, for the value asked for in the end.</summary>
    private static JsonObject GroupFor(string[] names, int depth, string value) =>
        names[depth] switch
        {
            "focus" when names[^1] == "lens_dioptres" && value != "null" => new JsonObject { ["mode"] = "at_distance" },
            "focus" when value == "\"at_distance\"" => new JsonObject { ["lens_dioptres"] = 1 },
            "focus" => new JsonObject { ["mode"] = "automatic" },
            "window" or "area" => JsonNode.Parse(Part)!.AsObject(),
            _ => []
        };
}
