using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Testing;

namespace Nagwag.Devices.Service.Tests.Hosting;

/// <summary>
/// What the device lists is what the model reads before it calls anything, so what a complete pretend camera with its
/// lights fitted lists is held to a committed golden file: every tool in the order the device lists it, with its
/// names, words, schemas and hints, and every resource and template with its address and words, so a change to any of
/// it is made on purpose.
/// </summary>
public class DeviceListingSnapshotTests
{
    /// <summary>The golden file the listing is held to, relative to the repository's root.</summary>
    private const string GoldenFile = "tests/Nagwag.Devices.Service.Tests/Hosting/DeviceListingSnapshot.json";

    /// <summary>The golden file an Eye without motors is held to.</summary>
    private const string FixedEyeGoldenFile =
        "tests/Nagwag.Devices.Service.Tests/Hosting/WithoutMotors/FixedEyeListingSnapshot.json";

    /// <summary>The golden file an Eye with fast photos on is held to.</summary>
    private const string FastPhotosGoldenFile =
        "tests/Nagwag.Devices.Service.Tests/Hosting/Fitting/Opening/FastPhotosListingSnapshot.json";

    /// <summary>How long a listing may take before the test gives up on it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>Indented JSON in MCP's own camel case, with the texts' characters left as they are.</summary>
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>
    /// A camera with its lights fitted lists its eight tools, its health, its lights' reading and its pictures'
    /// template as the golden file holds them, or the file is written again on purpose.
    /// </summary>
    [Test]
    public async Task ACameraWithLights_ListsItsEightTools_AndItsResources_AsTheGoldenFileHolds()
    {
        var listing = await SnapshotAsync();

        Golden.Match(GoldenFile, listing);
    }

    /// <summary>
    /// A camera without motors lists what the golden file of its own holds: no turning tool, and every other word the
    /// same.
    /// </summary>
    [Test]
    public async Task AnEyeWithoutMotors_ListsNoTurningTool_AsItsOwnGoldenFileHolds()
    {
        var listing = await SnapshotAsync("--Composition:Head=None");

        Golden.Match(FixedEyeGoldenFile, listing);
    }

    /// <summary>With fast photos on the device lists the watch's tool and its photos beside all the rest.</summary>
    [Test]
    public async Task WithFastPhotos_ItListsTheWatchToo_AsItsOwnGoldenFileHolds()
    {
        var listing = await SnapshotAsync("--CameraFeed:KeepOpen=True", "--CameraFeed:FastPhotos=True");

        Golden.Match(FastPhotosGoldenFile, listing);
    }

    /// <summary>
    /// With the bench's picture switch on the device lists the very same, so no caller is told of the switch and no
    /// tool can set it.
    /// </summary>
    [Test]
    public async Task WithThePictureSwitchOn_ItListsTheSame()
    {
        var off = await SnapshotAsync();

        var on = await SnapshotAsync("--Bench:PicturesInWatching=True");

        Assert.That(on, Is.EqualTo(off));
    }

    /// <summary>
    /// With photos kept for another time the device lists the very same, so a person's yes to a tool still stands
    /// after the number is changed.
    /// </summary>
    [Test]
    public async Task WithPhotosKeptForAnotherTime_ItListsTheSame()
    {
        var usual = await SnapshotAsync();

        var other = await SnapshotAsync("--Photos:MaxAge=00:05:00");

        Assert.That(other, Is.EqualTo(usual));
    }

    /// <summary>Two services built alike list the same text, so nothing in it depends on the run.</summary>
    [Test]
    public async Task TheListing_IsTheSameOnEveryBuild()
    {
        var first = await SnapshotAsync();

        var second = await SnapshotAsync();

        Assert.That(second, Is.EqualTo(first));
    }

    /// <summary>
    /// The camera composed as its program composes it, lights and all, with these arguments, served in memory, and
    /// everything it lists, as the golden file holds it.
    /// </summary>
    private static async Task<string> SnapshotAsync(params string[] args)
    {
        await using var service = CameraComposition.Compose(CompleteCamera.Arguments(args), new PretendEventFlow())
            .WithWebHost(web => web.UseTestServer())
            .Build();
        var server = InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);
        await service.StartAsync();
        await using var client = await InMemoryDeviceHost.ConnectAsync(server);

        var tools = await client.ListToolsAsync().AsTask().WaitAsync(Patience);
        var resources = await client.ListResourcesAsync().AsTask().WaitAsync(Patience);
        var templates = await client.ListResourceTemplatesAsync().AsTask().WaitAsync(Patience);

        var listing = DeviceListing.Of(tools, resources, templates);
        return JsonSerializer.Serialize(listing, Json);
    }

    /// <summary>Everything the device lists, each list in the order the device gave it.</summary>
    private sealed record DeviceListing(
        IReadOnlyList<ListedTool> Tools,
        IReadOnlyList<ListedResource> Resources,
        IReadOnlyList<ListedTemplate> ResourceTemplates)
    {
        /// <summary>The listing as the client was given it.</summary>
        public static DeviceListing Of(
            IEnumerable<McpClientTool> tools, IEnumerable<McpClientResource> resources,
            IEnumerable<McpClientResourceTemplate> templates) =>
            new(
                [.. tools.Select(tool => ListedTool.Of(tool.ProtocolTool))],
                [.. resources.Select(resource => ListedResource.Of(resource.ProtocolResource))],
                [.. templates.Select(template => ListedTemplate.Of(template.ProtocolResourceTemplate))]);
    }

    /// <summary>A tool as the model reads it: its names, its words, what it takes and gives, and its hints.</summary>
    private sealed record ListedTool(
        string Name,
        string? Title,
        string? Description,
        JsonElement InputSchema,
        JsonElement? OutputSchema,
        ListedHints? Hints)
    {
        /// <summary>The tool as MCP listed it.</summary>
        public static ListedTool Of(Tool tool) =>
            new(tool.Name, tool.Title, tool.Description, tool.InputSchema, tool.OutputSchema,
                ListedHints.Of(tool.Annotations));
    }

    /// <summary>What a tool says of itself: whether it only reads, destroys, can be repeated and reaches out.</summary>
    private sealed record ListedHints(bool? ReadOnly, bool? Destructive, bool? Idempotent, bool? OpenWorld)
    {
        /// <summary>The four hints of a tool's annotations, or none when it has no annotations.</summary>
        public static ListedHints? Of(ToolAnnotations? annotations) =>
            annotations is null
                ? null
                : new ListedHints(annotations.ReadOnlyHint, annotations.DestructiveHint, annotations.IdempotentHint,
                    annotations.OpenWorldHint);
    }

    /// <summary>A resource read at a fixed address.</summary>
    private sealed record ListedResource(
        string Name,
        string? Title,
        string Uri,
        string? MimeType,
        string? Description)
    {
        /// <summary>The resource as MCP listed it.</summary>
        public static ListedResource Of(Resource resource) =>
            new(resource.Name, resource.Title, resource.Uri, resource.MimeType, resource.Description);
    }

    /// <summary>A resource read at an address the caller fills in.</summary>
    private sealed record ListedTemplate(
        string Name,
        string? Title,
        string UriTemplate,
        string? MimeType,
        string? Description)
    {
        /// <summary>The template as MCP listed it.</summary>
        public static ListedTemplate Of(ResourceTemplate template) =>
            new(template.Name, template.Title, template.UriTemplate, template.MimeType, template.Description);
    }
}
