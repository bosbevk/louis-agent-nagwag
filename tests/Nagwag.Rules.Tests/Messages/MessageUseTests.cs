using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Nagwag.Rules.Tests.Messages;

/// <summary>
/// An assembly is held to having message enums once it writes a message through the framework, and not for using
/// anything else from the package the messages come in.
/// </summary>
public sealed class MessageUseTests
{
    private string _base = null!;

    /// <summary>A place of its own for the assemblies a test compiles.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the compiled assemblies away again.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>The projects that write messages today are held.</summary>
    [TestCase("Nagwag.Bench.Cli.dll")]
    [TestCase("Nagwag.Devices.Service.dll")]
    [TestCase("Nagwag.DocDiagrams.dll")]
    [TestCase("Nagwag.Packs.Watch.dll")]
    public void AProjectWithMessages_IsHeld(string file) =>
        Assert.That(MessageEnums.UsesMessages(Path.Combine(AppContext.BaseDirectory, file)), Is.True);

    /// <summary>Filling a template, logging one and naming its holes each count as writing a message.</summary>
    [TestCase("""
              class Writer
              {
                  string Write(System.Enum message) => LouisAgent.Abstractions.Messages.MessageText.Format(message);
              }
              """, TestName = "AFilledTemplate_IsHeld")]
    [TestCase("""
              class Writer(Microsoft.Extensions.Logging.ILogger logger)
              {
                  void Write(System.Enum message) => LouisAgent.Abstractions.Logging.MessageLogging.Log(
                      logger, Microsoft.Extensions.Logging.LogLevel.Information, message);
              }
              """, TestName = "ALoggedMessage_IsHeld")]
    [TestCase("""
              enum Greeting { [LouisAgent.Abstractions.Messages.Holes(typeof(string))] Hello }
              """, TestName = "ANamedHolesRecord_IsHeld")]
    public void AWrittenMessage_IsHeld(string source) =>
        Assert.That(MessageEnums.UsesMessages(Compile(source)), Is.True);

    /// <summary>An agent's identity comes from the same package, and says nothing of messages.</summary>
    [Test]
    public void AnIdentityWithNoMessage_IsNotHeld()
    {
        const string source = """
                              class Holder(LouisAgent.Abstractions.Packs.IAgentIdentity who)
                              {
                                  string Name => who.Name;
                              }
                              """;

        Assert.That(MessageEnums.UsesMessages(Compile(source)), Is.False);
    }

    /// <summary>The path of an assembly compiled from the source, over everything these tests run with.</summary>
    private string Compile(string source)
    {
        var loaded = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);
        var compilation = CSharpCompilation.Create("Planted", [CSharpSyntaxTree.ParseText(source)],
            loaded.Select(path => MetadataReference.CreateFromFile(path)),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        Directory.CreateDirectory(_base);
        string assembly = Path.Combine(_base, "Planted.dll");
        var result = compilation.Emit(assembly);
        Assert.That(result.Diagnostics.Where(problem => problem.Severity == DiagnosticSeverity.Error), Is.Empty);
        return assembly;
    }
}
