using System.Text.Encodings.Web;
using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Lights;
using Nagwag.Testing;

namespace Nagwag.Devices.Service.Tests.Messages;

/// <summary>
/// The texts the device's tools answer the model are part of what the model reads, so every *ToolMessage enum is
/// held to a committed golden file, each text keyed by its enum and member. Holes are written as in the source,
/// {Name}, never filled, so a wording change is deliberate and its diff is reviewed.
/// </summary>
public class ToolMessageSnapshotTests
{
    /// <summary>The golden file the texts are held to, relative to the repository's root.</summary>
    private const string GoldenFile = "tests/Nagwag.Devices.Service.Tests/Messages/ToolMessageSnapshot.json";

    /// <summary>Indented JSON, with the texts' characters left as they are.</summary>
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>Every *ToolMessage enum in the device service with Messages somewhere in its namespace.</summary>
    private static readonly Type[] ToolMessages =
    [
        .. typeof(LightsToolMessage).Assembly.GetTypes()
            .Where(type => type.IsEnum && type.Name.EndsWith("ToolMessage", StringComparison.Ordinal) &&
                           (type.Namespace?.Split('.').Contains("Messages") ?? false))
    ];

    /// <summary>Every text as its template, keyed {Enum}.{Member}, as the golden file holds them.</summary>
    private static string Snapshot()
    {
        var texts = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var type in ToolMessages)
        {
            foreach (var message in Enum.GetValues(type).Cast<Enum>())
            {
                // Add, not the indexer: a key made twice would overwrite a text without a sound.
                texts.Add($"{type.Name}.{Enum.GetName(type, message)}",
                    MessageText.Template(message).ReplaceLineEndings("\n"));
            }
        }

        return JsonSerializer.Serialize(texts, Json);
    }

    /// <summary>What the tools tell the model matches the golden file, or it is written again on purpose.</summary>
    [Test]
    public void WhatTheToolsTellTheModel_MatchesTheGoldenFile()
    {
        Golden.Match(GoldenFile, Snapshot());
    }

    /// <summary>Two snapshots give the same text, so nothing in it depends on the machine or the run.</summary>
    [Test]
    public void TheSnapshot_IsTheSameOnEveryBuild()
    {
        var first = Snapshot();

        var second = Snapshot();

        Assert.That(second, Is.EqualTo(first));
    }
}
