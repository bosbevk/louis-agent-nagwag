using System.Xml.Linq;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Nagwag.Rules.Tests.Layout;
using Nagwag.Rules.Tests.Projects.Packages;

namespace Nagwag.Rules.Tests.Projects.Adapters;

/// <summary>Only the picture library takes SkiaSharp. Its tests can draw pictures through that reference.</summary>
public sealed class DrawingLibraryTests
{
    private const string Library = "SkiaSharp";
    private const string Pictures = "src/Nagwag.Pictures/";

    /// <summary>Checks the packages each project takes and the names its code uses.</summary>
    [Test]
    public void OnlyPictures_TakesTheDrawingLibrary()
    {
        var root = RepositoryFiles.FindRoot();
        var takers = BuildFileWalk.Of(root).AllowedBuildFiles
            .Where(path => TakesDrawingLibrary(XDocument.Load(Path.Combine(root, path))));
        Assert.That(takers, Is.EqualTo(new[] { Pictures + "Nagwag.Pictures.csproj" }));

        var outside = CSharpFiles.All
            .Where(file => !file.Path.StartsWith(Pictures, StringComparison.Ordinal) &&
                           !file.Path.StartsWith("tests/Nagwag.Pictures.Tests/", StringComparison.Ordinal))
            .Where(file => file.Root.DescendantNodes().OfType<IdentifierNameSyntax>()
                .Any(name => name.Identifier.ValueText == Library))
            .Select(file => file.Path);
        Assert.That(outside, Is.Empty);
    }

    /// <summary>Both the library and its native packages belong to the one project.</summary>
    private static bool TakesDrawingLibrary(XDocument project) =>
        project.Descendants()
            .Where(item => BuildFileAllowList.IsNamed(item.Name.LocalName, "PackageReference"))
            .SelectMany(item => ((string?)item.Attribute(BuildFileAllowList.Include) ?? "")
                .Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            .Any(name => name.Equals(Library, StringComparison.OrdinalIgnoreCase) ||
                         name.StartsWith(Library + ".", StringComparison.OrdinalIgnoreCase));
}
