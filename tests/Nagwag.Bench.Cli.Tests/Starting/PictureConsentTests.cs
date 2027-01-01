using System.Text;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Starting;

/// <summary>When a picture may go to the AI, by what the settings hold.</summary>
public sealed class PictureConsentTests
{
    /// <summary>It is on until a person says no, and both words count however they are written.</summary>
    [TestCase("{ }", true)]
    [TestCase("""{ "Pictures": { } }""", true)]
    [TestCase("""{ "Pictures": { "GoToTheAi": true } }""", true)]
    [TestCase("""{ "Pictures": { "gototheai": " True " } }""", true)]
    [TestCase("""{ "Pictures": { "GoToTheAi": false } }""", false)]
    [TestCase("""{ "Pictures": { "GoToTheAi": "FALSE" } }""", false)]
    public void ItIsOn_UntilAPersonSaysNo(string file, bool given) =>
        Assert.That(PictureConsent.IsGiven(Read(file)), Is.EqualTo(given));

    /// <summary>
    /// Anything else may be a no somebody misspelt, so it stops the start in one line that names the setting and never
    /// what it holds.
    /// </summary>
    [TestCase("\"\"")]
    [TestCase("\"  \"")]
    [TestCase("null")]
    [TestCase("\"treu\"")]
    [TestCase("1")]
    [TestCase("0")]
    [TestCase("\"no\"")]
    [TestCase("\"off\"")]
    [TestCase("\"true, false\"")]
    [TestCase("""{ "Front": "true" }""")]
    public void AnyOtherValue_StopsTheStart(string held)
    {
        var settings = Read($$"""{ "Pictures": { "GoToTheAi": {{held}} } }""");

        var refused = Assert.Throws<DamagedSettingsException>(() => PictureConsent.IsGiven(settings))!;

        Assert.That(refused.Message, Is.EqualTo(
            "Pictures:GoToTheAi can't be read. It is true or false. Mend it, or take it away, wherever you set it."));
    }

    /// <summary>The old name at true gives nothing and stops nothing: the new one decides, and it is told.</summary>
    [TestCase("""{ "Pictures": { "GoToClaude": true } }""", true)]
    [TestCase("""{ "Pictures": { "GoToClaude": " True ", "GoToTheAi": true } }""", true)]
    [TestCase("""{ "Pictures": { "GoToClaude": true, "GoToTheAi": false } }""", false)]
    public void TheOldNameAtTrue_IsOnlyTold(string file, bool given)
    {
        var settings = Read(file);

        Assert.That((PictureConsent.IsGiven(settings), PictureConsent.HasOldName(settings)), Is.EqualTo((given, true)));
    }

    /// <summary>
    /// Whoever once said no under the old name, or wrote what nobody can read, is never overruled: the start stops with
    /// the new name and the command that sets it, even where the new one says yes.
    /// </summary>
    [Test]
    public void TheOldNameAtAnythingElse_StopsTheStart(
        [Values("false", "\"False\"", "null", "\"\"", "\"no\"", "\"treu\"", "0", """{ "Front": "true" }""")]
        string held, [Values("", ", \"GoToTheAi\": true")] string beside)
    {
        var settings = Read($$"""{ "Pictures": { "GoToClaude": {{held}}{{beside}} } }""");

        var refused = Assert.Throws<DamagedSettingsException>(() => PictureConsent.IsGiven(settings))!;

        Assert.That(refused.Message, Is.EqualTo(
            """
            Pictures:GoToClaude is called Pictures:GoToTheAi now, and yours doesn't say true, so I haven't started.
            Photos go to the AI unless the new one says false. To keep them from it, from the chat's project folder:
              dotnet user-secrets set "Pictures:GoToTheAi" false
            Then take the old one away, wherever you set it. If that is your user secrets:
              dotnet user-secrets remove "Pictures:GoToClaude"
            """.ReplaceLineEndings("\n")));
    }

    /// <summary>The program is committed with the setting there to be found, at what it is without the file.</summary>
    [Test]
    public void AsCommitted_ItIsOn_UnderItsNewNameAlone()
    {
        var committed = new ConfigurationBuilder()
            .AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json"))
            .Build();

        Assert.That((committed["Pictures:GoToTheAi"], PictureConsent.Default, PictureConsent.HasOldName(committed)),
            Is.EqualTo(("True", true, false)));
    }

    /// <summary>
    /// A file that keeps photos here is overruled by a no in whatever counts over it, and that is known. A yes over a
    /// file that says no overrules nothing.
    /// </summary>
    [TestCase("true", "false", false, true)]
    [TestCase("true", null, true, false)]
    [TestCase("false", "true", true, false)]
    [TestCase("false", "false", false, false)]
    public void PhotosStay_UntilSomethingOverTheFileSaysNo(string file, string? over, bool stays, bool isOverruled)
    {
        var settings = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [PictureConsent.StayHere] = file })
            .AddInMemoryCollection(over is null ? [] : [new(PictureConsent.StayHere, over)]).Build();

        Assert.That((PictureConsent.StaysHere(settings), PictureConsent.IsStayOverruled(settings)),
            Is.EqualTo((stays, isOverruled)));
    }

    /// <summary>Photos stay here until somebody says no, in the committed file and where it says nothing.</summary>
    [TestCase("{ }", true)]
    [TestCase("""{ "Pictures": { "GoToTheAi": true } }""", true)]
    [TestCase("""{ "Pictures": { "StayHere": false } }""", false)]
    public void PhotosStay_WhereNobodySaysNo(string file, bool stays)
    {
        var committed = new ConfigurationBuilder()
            .AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json")).Build();

        Assert.That(PictureConsent.StaysHere(Read(file)), Is.EqualTo(stays));
        Assert.That(committed[PictureConsent.StayHere], Is.EqualTo("True"));
    }

    /// <summary>The settings a file with these words gives.</summary>
    private static IConfigurationRoot Read(string file)
    {
        using var json = new MemoryStream(Encoding.UTF8.GetBytes(file));
        return new ConfigurationBuilder().AddJsonStream(json).Build();
    }
}
