using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Nagwag.Rules.Tests.Layout;

namespace Nagwag.Rules.Tests.Concurrency;

/// <summary>
/// Keeps every lock in synchronous code, so no await can come between taking a lock and letting it go. Work that
/// must await while it is guarded takes a SemaphoreSlim of one with WaitAsync instead.
/// </summary>
/// <seealso href="https://learn.microsoft.com/dotnet/standard/asynchronous-programming-patterns/async-coordination-primitives-advanced">Async coordination primitives</seealso>
/// <seealso href="https://learn.microsoft.com/dotnet/csharp/language-reference/proposals/csharp-13.0/lock-object">The Lock object, C# 13</seealso>
public sealed class LocksStaySynchronousTests
{
    private const string Hint = """
                                a lock sits only in a synchronous method: move the locked step into a small
                                synchronous method of its own, or, when the guarded work awaits, take a
                                SemaphoreSlim(1, 1) with WaitAsync (.claude/rules/csharp-locks.md)
                                """;

    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>No file of the repository holds or waits on a lock in async code.</summary>
    [Test]
    public void NoLock_SitsInAsyncCode() => Assert.That(Problems(CSharpFiles.All), Is.Empty, Hint);

    /// <summary>A lock in an async method is named with its line.</summary>
    [Test]
    public void ALockInAnAsyncMethod_IsNamed()
    {
        Plant("class X\n{\n    async Task Run() { lock (this) { } await Task.Yield(); }\n}");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.EqualTo(new[] { "src/Nagwag.A/X.cs:3" }));
    }

    /// <summary>A lock in an async lambda is named, though the method around it is synchronous.</summary>
    [Test]
    public void ALockInAnAsyncLambda_IsNamed()
    {
        Plant("class X\n{\n    void Run()\n    {\n"
              + "        Func<Task> step = async () => { lock (this) { } await Task.Yield(); };\n    }\n}");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.EqualTo(new[] { "src/Nagwag.A/X.cs:5" }));
    }

    /// <summary>A lock in an async local function is named, though the method around it is synchronous.</summary>
    [Test]
    public void ALockInAnAsyncLocalFunction_IsNamed()
    {
        Plant("class X\n{\n    void Run()\n    {\n"
              + "        async Task Step() { lock (this) { } await Task.Yield(); }\n    }\n}");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.EqualTo(new[] { "src/Nagwag.A/X.cs:5" }));
    }

    /// <summary>A Monitor taken in an async method is named, by its short name and spelled out.</summary>
    [Test]
    public void AMonitorInAnAsyncMethod_IsNamed()
    {
        Plant("class X\n{\n    async Task Run()\n    {\n        Monitor.Enter(this);\n"
              + "        System.Threading.Monitor.TryEnter(this);\n        await Task.Yield();\n    }\n}");

        Assert.That(Problems(CSharpFiles.In(_base)),
            Is.EqualTo(new[] { "src/Nagwag.A/X.cs:5", "src/Nagwag.A/X.cs:6" }));
    }

    /// <summary>A blocking Wait in an async method is named.</summary>
    [Test]
    public void ABlockingWaitInAnAsyncMethod_IsNamed()
    {
        Plant("class X\n{\n    async Task Run() { _gate.Wait(); await Task.Yield(); }\n}");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.EqualTo(new[] { "src/Nagwag.A/X.cs:3" }));
    }

    /// <summary>A lock in top-level statements that await is named.</summary>
    [Test]
    public void ALockInTopLevelStatementsThatAwait_IsNamed()
    {
        Plant("var gate = new object();\nlock (gate) { }\nawait Task.Yield();", "Program.cs");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.EqualTo(new[] { "src/Nagwag.A/Program.cs:2" }));
    }

    /// <summary>A lock in top-level statements that only await a foreach is named.</summary>
    [Test]
    public void ALockInTopLevelStatementsWithAnAwaitForeach_IsNamed()
    {
        Plant("var gate = new object();\nlock (gate) { }\nawait foreach (var x in Items()) { }", "Program.cs");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.EqualTo(new[] { "src/Nagwag.A/Program.cs:2" }));
    }

    /// <summary>A lock in top-level statements that only await a using is named.</summary>
    [Test]
    public void ALockInTopLevelStatementsWithAnAwaitUsing_IsNamed()
    {
        Plant("var gate = new object();\nlock (gate) { }\nawait using var s = Open();", "Program.cs");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.EqualTo(new[] { "src/Nagwag.A/Program.cs:2" }));
    }

    /// <summary>A lock in a synchronous lambda inside an async method is fine.</summary>
    [Test]
    public void ALockInASynchronousLambdaInAnAsyncMethod_Passes()
    {
        Plant("class X\n{\n    async Task Run()\n    {\n"
              + "        Action step = () => { lock (this) { } };\n        step();\n        await Task.Yield();\n"
              + "    }\n}");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.Empty);
    }

    /// <summary>A Wait(0), a try that never waits, is fine in an async method.</summary>
    [Test]
    public void AWaitOfZeroInAnAsyncMethod_Passes()
    {
        Plant("class X\n{\n    async Task Run() { if (_gate.Wait(0)) { } await Task.Yield(); }\n}");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.Empty);
    }

    /// <summary>A lock, a Monitor and a Wait in a synchronous method are fine.</summary>
    [Test]
    public void ALockInASynchronousMethod_Passes()
    {
        Plant("class X\n{\n    void Run() { lock (this) { } Monitor.Enter(this); _gate.Wait(); }\n}");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.Empty);
    }

    /// <summary>Writes a C# file into the planted tree's one project.</summary>
    private void Plant(string code, string name = "X.cs")
    {
        string full = Path.Combine(_base, "src", "Nagwag.A", name);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, code);
    }

    /// <summary>The path and line of each lock held or waited on in async code.</summary>
    private static List<string> Problems(IEnumerable<CSharpFiles.CSharpFile> files) =>
        files.SelectMany(file => file.Root.DescendantNodes()
                .Where(node => node is LockStatementSyntax || node is InvocationExpressionSyntax call && Holds(call))
                .Where(InAsyncCode)
                .Select(found => $"{file.Path}:{found.GetLocation().GetLineSpan().StartLinePosition.Line + 1}"))
            .ToList();

    /// <summary>
    /// A call that takes a Monitor, or waits blocking: any Wait but Wait(0), a try that never waits. Only names are
    /// read, so a blocking Wait on a task counts too, which the rule wants out of async code as well.
    /// </summary>
    private static bool Holds(InvocationExpressionSyntax call) =>
        call.Expression is MemberAccessExpressionSyntax member && member.Name.Identifier.Text switch
        {
            "Enter" or "TryEnter" => member.Expression is IdentifierNameSyntax { Identifier.Text: "Monitor" }
                or MemberAccessExpressionSyntax { Name.Identifier.Text: "Monitor" },
            "Wait" => call.ArgumentList.Arguments is not [{ Expression: LiteralExpressionSyntax { Token.Text: "0" } }],
            _ => false
        };

    /// <summary>
    /// Whether the nearest method, local function or lambda around it is async, or, with none, whether the file's
    /// top-level statements await.
    /// </summary>
    private static bool InAsyncCode(SyntaxNode found) =>
        found.Ancestors().FirstOrDefault(IsABody) switch
        {
            MethodDeclarationSyntax method => method.Modifiers.Any(SyntaxKind.AsyncKeyword),
            LocalFunctionStatementSyntax local => local.Modifiers.Any(SyntaxKind.AsyncKeyword),
            AnonymousFunctionExpressionSyntax lambda => lambda.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword),
            null => found.Ancestors().OfType<GlobalStatementSyntax>().Any() && TopLevelAwaits(found.SyntaxTree),
            _ => false
        };

    /// <summary>
    /// Whether the file's top-level statements await outside any lambda or local function: an await, an await
    /// foreach or an await using each makes the program's entry async.
    /// </summary>
    private static bool TopLevelAwaits(SyntaxTree tree) =>
        tree.GetRoot().DescendantTokens().Where(token => token.IsKind(SyntaxKind.AwaitKeyword))
            .Any(awaiting => awaiting.Parent!.AncestorsAndSelf().FirstOrDefault(IsABody) is null);

    /// <summary>A body a lock can sit in: a method, a constructor, an accessor, a local function or a lambda.</summary>
    private static bool IsABody(SyntaxNode node) =>
        node is BaseMethodDeclarationSyntax or AccessorDeclarationSyntax or LocalFunctionStatementSyntax
            or AnonymousFunctionExpressionSyntax;
}
