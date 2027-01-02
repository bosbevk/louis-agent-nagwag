using System.ClientModel;
using System.ClientModel.Primitives;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Cli.Thinking.Forms;
using OpenAI;

namespace Nagwag.Bench.Cli.Tests.Thinking.Forms;

/// <summary>What a server on this computer is sent when it has to fill in a form.</summary>
public sealed class WholeFormTests
{
    private const string Form = """{"type":"object","properties":{"steps":{"type":"array","maxItems":1}}}""";

    /// <summary>The form goes along with its limits, and the model is given no room to think first.</summary>
    [Test]
    public void AForm_GoesOutWhole_AndLeavesNoRoomToThink()
    {
        using var schema = JsonDocument.Parse(Form);
        var sent = Ask(ChatResponseFormat.ForJsonSchema(schema.RootElement, "Seen"));

        var form = sent.GetProperty("response_format").GetProperty("json_schema");
        Assert.That(form.GetProperty("name").GetString(), Is.EqualTo("Seen"));
        Assert.That(JsonElement.DeepEquals(form.GetProperty("schema"), schema.RootElement), Is.True);
        Assert.That(sent.GetProperty("thinking_budget_tokens").GetInt32(), Is.Zero);
        Assert.That(sent.GetProperty("logit_bias").GetRawText(), Is.EqualTo("""[["\n",false],["\n\n",false]]"""),
            "an answer on one line is a shorter one");
    }

    /// <summary>A question that asks for no form goes out as it was.</summary>
    [Test]
    public void WithoutAForm_NothingIsAdded()
    {
        var sent = Ask(format: null);

        Assert.That(sent.EnumerateObject().Select(field => field.Name), Is.EquivalentTo(new[] { "messages", "model" }));
    }

    /// <summary>What goes to the server when this is asked for, which answers with nothing of use.</summary>
    private static JsonElement Ask(ChatResponseFormat? format)
    {
        using var server = new Listener();
        using var http = new HttpClient(server);
        var options = new OpenAIClientOptions
        {
            Endpoint = new Uri("http://127.0.0.1:1/v1"),
            Transport = new HttpClientPipelineTransport(http)
        };
        using var client = new WholeFormClient(
            new OpenAIClient(new ApiKeyCredential("test"), options).GetChatClient("any").AsIChatClient());

        Assert.ThrowsAsync<ClientResultException>(() =>
            client.GetResponseAsync("What do they do?", new ChatOptions { ResponseFormat = format }));
        using var sent = JsonDocument.Parse(server.Sent);
        return sent.RootElement.Clone();
    }

    /// <summary>Keeps what it is sent and refuses it, and reaches no network.</summary>
    private sealed class Listener : HttpMessageHandler
    {
        /// <summary>The last request's body.</summary>
        public string Sent { get; private set; } = "";

        /// <inheritdoc />
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Sent = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.BadRequest);
        }
    }
}
