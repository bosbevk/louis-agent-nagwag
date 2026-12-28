using System.Text.Json;
using Microsoft.AspNetCore.Http;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Service.IntegrationTests.WatchPack.Photos;
using Nagwag.Packs.Watch.Noticing.Asking;

namespace Nagwag.Devices.Service.IntegrationTests.WatchPack.Noticing;

/// <summary>Which failures of a real ask still show that the Eye answered.</summary>
[Category("Integration")]
[NonParallelizable]
public sealed class EyeSensorReaderTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    /// <summary>After either an incomplete reading or an error of the protocol, the next ask can read both.</summary>
    [Test]
    public async Task AnAnswerThatCantBeRead_ShowsThatTheEyeIsThere()
    {
        await using var eye = await StagedEye.StartAsync([]);
        await using var reader = new EyeSensorReader(eye.Address, Patience);
        eye.Stage(RequestMethods.ToolsCall, async (context, _) =>
        {
            using var request = await JsonDocument.ParseAsync(context.Request.Body);
            var id = request.RootElement.GetProperty("id");
            var ask = eye.CountOf(RequestMethods.ToolsCall);
            if (ask == 3)
            {
                var error = new { code = -32602, message = "Invalid params" };
                await context.Response.WriteAsJsonAsync(new { jsonrpc = "2.0", id, error });
                return;
            }

            var reading = ask == 1
                ? """{"radar":null}"""
                : """{"radar":{"detected":false,"metres":0},"heat":{"detected":true}}""";
            var structuredContent = JsonSerializer.Deserialize<JsonElement>(reading);
            var result = new { content = Array.Empty<object>(), structuredContent };
            await context.Response.WriteAsJsonAsync(new { jsonrpc = "2.0", id, result });
        });

        for (int pair = 0; pair < 2; pair++)
        {
            Assert.That(await reader.ReadAsync(CancellationToken.None), Is.EqualTo(PresenceAnswer.Unread));
            Assert.That(await reader.ReadAsync(CancellationToken.None),
                Is.EqualTo(new PresenceAnswer(MotionSensor: true, Radar: false)));
        }
    }

    /// <summary>With no address there is no ask. With the server gone, the connection fails.</summary>
    [Test]
    public async Task WhereNobodyAnswers_NothingIsSaidOfTheEye()
    {
        await using var nobody = new EyeSensorReader(null, Patience);
        Assert.That(await nobody.ReadAsync(CancellationToken.None), Is.EqualTo(PresenceAnswer.Nothing));

        var eye = await StagedEye.StartAsync([]);
        var address = eye.Address;
        await eye.DisposeAsync();
        await using var stopped = new EyeSensorReader(address, Patience);
        await Assert.ThatAsync(() => stopped.ReadAsync(CancellationToken.None), Throws.Exception);
    }
}
