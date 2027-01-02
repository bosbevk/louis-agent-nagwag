using System.Net;
using System.Text.Json;
using Anthropic.Exceptions;
using Nagwag.Bench.Cli.Thinking.Failing;

namespace Nagwag.Bench.Cli.Tests.Thinking.Failing;

/// <summary>What the log may have of a refusal: why, and never a key or words of the chat.</summary>
public sealed class RefusalReasonTests
{
    /// <summary>The rule that was broken stays, and whatever is quoted goes.</summary>
    [TestCase("messages.3.content.1: Invalid `signature` in `thinking` block.",
        "messages.3.content.1: Invalid `signature` in `thinking` block.")]
    [TestCase("It doesn't fit: \"is my wife there?\" and 'who is it?' and `is he in`.",
        "It doesn't fit: [...] and [...] and [...].")]
    [TestCase("Cut off: \"is my wife", "Cut off: [...]")]
    [TestCase("The key sk-ant-api03-Ab_9 is wrong.", "The key [...] is wrong.")]
    public void ItSaysWhy_WithNothingQuoted(string said, string logged)
    {
        var body = JsonSerializer.Serialize(new { type = "error", error = new { message = said } });

        Assert.That(RefusalReason.Of(new IOException("", Refused(body))), Is.EqualTo(logged));
    }

    /// <summary>A body of another shape, and a failure of another kind, give no reason.</summary>
    [TestCase("is my wife there?")]
    [TestCase("[]")]
    [TestCase("{}")]
    public void WithNoReasonInIt_NothingIsSaid(string body)
    {
        Assert.That(RefusalReason.Of(Refused(body)), Is.Empty);
        Assert.That(RefusalReason.Of(new IOException(body)), Is.Empty);
    }

    private static AnthropicBadRequestException Refused(string body) =>
        new(new HttpRequestException()) { StatusCode = HttpStatusCode.BadRequest, ResponseBody = body };
}
