using System.Globalization;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Models;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting.ChatProgram;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Kept;

/// <summary>"What happened yesterday?", asked of the program itself.</summary>
[Category("Integration")]
[NonParallelizable]
public class WholeDayTests
{
    /// <summary>The person reads that day's events in their order, and no model is asked to write them.</summary>
    [Test]
    public async Task ADaysEvents_ComeInOrder_WithNoModel()
    {
        await using var eye = await PretendEye.StartAsync();
        using var model = new ModelStandIn { Running = "gemma-4-e4b" };
        using var program = new ChatProgram();
        var day = DateTime.Today.AddDays(-1);
        Plant(program.Folder, day.AddHours(13), people: 0);
        Plant(program.Folder, day.AddHours(12), people: 1);
        var start = program.PrepareForTheEye(("Llm:Profiles:gemma:Endpoint", $"{model.Address}/v1"));
        start.Environment.Remove(KeyVariable);
        foreach (var argument in new[] { "--settings", "gemma-gemma.json", "What happened yesterday?" })
            start.ArgumentList.Add(argument);

        var written = await RunToItsEndAsync(start, exitCode: 0);

        var date = day.ToString("d MMMM", CultureInfo.InvariantCulture);
        Assert.That(string.Join(' ', written.Split((char[])[' ', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries)),
            Does.Contain($"At {date} 12:00 somebody. At {date} 13:00 nobody that I saw."));
        Assert.That(model.Bodies, Has.None.Contains("What happened yesterday?"));
    }

    private static void Plant(string root, DateTime began, int people)
    {
        var (day, time) = ($"{began:yyyy-MM-dd}", $"{began:HH-mm-ss}");
        var at = began.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
        var folder = Directory.CreateDirectory(Path.Combine(root, "events", day, time)).FullName;
        File.WriteAllText(Path.Combine(folder, "what-it-saw.json"), $$"""
            {
              "startedAt": "{{at}}", "noticedBy": "radar", "lookingModel": "looker", "managerModel": "manager",
              "photos": [{
                "file": "photo-1.jpg", "takenAt": "{{at}}", "askedFor": false,
                "readings": [{ "stage": "story", "at": "{{at}}", "people": {{people}}, "said": "a road" }]
              }]
            }
            """);
    }
}
