using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Sections.Scenes;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Taking;

namespace Nagwag.Bench.Cli.Tests.Starting.Sections.Scenes;

/// <summary>In which forms a model gets the scene, and on which drawing, as a person sets it.</summary>
public sealed class ScenesOptionsTests
{
    private const string Forms = "ModelScenes:haiku:Forms";
    private const string Drawing = "Scenes:BackgroundFile";

    /// <summary>The forms stand in the order they are written in, and a model with none named gets JSON.</summary>
    [Test]
    public void AModel_GetsTheFormsNamedForIt()
    {
        var settings = Set(($"{Forms}:0", "Text"), ($"{Forms}:1", "svg"), (Drawing, ""));

        Assert.That(ScenesOptions.ReadFrom(settings, "haiku").Forms,
            Is.EqualTo(new[] { SceneForm.Text, SceneForm.Svg }));
        Assert.That(ScenesOptions.ReadFrom(settings, "gemma"), Is.EqualTo(SceneSetup.Default));
    }

    /// <summary>A list that can't be read stops the start by its name, whichever model runs, and isn't shown.</summary>
    [TestCase("", "")]
    [TestCase(":0", "yaml")]
    [TestCase(":0", "")]
    [TestCase(":0:0", "json")]
    [TestCase("", "json")]
    public void AListThatCannotBeRead_StopsTheStart(string at, string written) =>
        AssertStops(($"{Forms}{at}", written));

    /// <summary>So does a form that is there twice.</summary>
    [Test]
    public void AFormThatIsThereTwice_StopsTheStart() =>
        AssertStops(($"{Forms}:0", "json"), ($"{Forms}:1", "JSON"));

    /// <summary>
    /// A shorter list over a longer one would keep the end of it, so that stops the start too, and a list as long
    /// doesn't.
    /// </summary>
    [Test]
    public void AListThatWouldKeepOldForms_StopsTheStart()
    {
        IConfiguration Lay(params string[] forms) => new ConfigurationBuilder()
            .AddConfiguration(Set(($"{Forms}:0", "text")))
            .AddInMemoryCollection([new($"{Forms}:0", "text"), new($"{Forms}:1", "svg")])
            .AddInMemoryCollection(forms.Index()
                .Select(form => new KeyValuePair<string, string?>($"{Forms}:{form.Index}", form.Item)))
            .Build();

        Assert.That(Assert.Throws<DamagedSettingsException>(() => ModelScenes.RequireReadable(Lay("json")))!.Message,
            Does.StartWith($"{Forms} is a list in two places"));
        Assert.DoesNotThrow(() => ModelScenes.RequireReadable(Lay("json", "text")));
        Assert.DoesNotThrow(() => ModelScenes.RequireReadable(Lay()));
    }

    /// <summary>A drawing that can't be used stops the start by the setting's name, never by the path.</summary>
    [Test]
    public void ADrawingThatCannotBeUsed_StopsTheStart([Values] bool isThere)
    {
        var file = Path.Combine(TestContext.CurrentContext.WorkDirectory, $"{Guid.NewGuid():N}.svg");
        if (isThere) File.WriteAllText(file, "no drawing");
        try
        {
            var stop = Assert.Throws<DamagedSettingsException>(() =>
                ScenesOptions.ReadFrom(Set((Drawing, file)), "haiku"))!;
            Assert.That(stop.Message, Does.StartWith($"The file {Drawing} names can't be used")
                .And.Not.Contain(Path.GetFileName(file)));
        }
        finally
        {
            File.Delete(file);
        }
    }

    private static void AssertStops(params (string Name, string Value)[] settings) =>
        Assert.That(Assert.Throws<DamagedSettingsException>(() => ModelScenes.RequireReadable(Set(settings)))!.Message,
            Does.StartWith($"{Forms} can't be read").And.Not.Contain("yaml"));

    private static IConfiguration Set(params (string Name, string Value)[] settings) => new ConfigurationBuilder()
        .AddInMemoryCollection(settings.ToDictionary(set => set.Name, string? (set) => set.Value)).Build();
}
