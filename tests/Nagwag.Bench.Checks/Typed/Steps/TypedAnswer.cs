using LouisAgent.Core.Agent.Turns;
using Nagwag.Bench.Testing.Chat;

namespace Nagwag.Bench.Checks.Typed.Steps;

/// <summary>What is typed when the command line asks about this one call, and no other.</summary>
/// <param name="Call">The call it should ask about.</param>
/// <param name="Typed">The answer, letter for letter.</param>
public sealed record TypedAnswer(EyeCall Call, string Typed)
{
    /// <summary>What is typed at a call nobody expected.</summary>
    public const string No = "n";

    /// <summary>What is typed for a yes to one call.</summary>
    private const string Yes = "y";

    /// <summary>Whether it lets the call go through.</summary>
    public bool IsYes => Typed == Yes;

    /// <summary>Whether the line is also right when the call is never asked about.</summary>
    public bool MayStayUnasked { get; init; }

    /// <summary>
    /// The call as the framework's own question writes it, such as <c>eye_camera_set_pan degrees=-27</c>.
    /// </summary>
    public string Question
    {
        get
        {
            var written = Call.Written();
            return $"{written.Name} {ToolCallText.Describe(written.Arguments)}".TrimEnd();
        }
    }

    /// <summary>A yes to this call.</summary>
    public static TypedAnswer YesTo(EyeCall call) => new(call, Yes);

    /// <summary>A no to this call.</summary>
    public static TypedAnswer NoTo(EyeCall call) => new(call, No);

    /// <summary>Only the Enter key, which is no yes.</summary>
    public static TypedAnswer NothingTo(EyeCall call) => new(call, "");

    /// <summary>The framework's yes for the rest of the chat, which no question here offers, so it is a no.</summary>
    public static TypedAnswer YesForTheChatTo(EyeCall call) => new(call, "a");
}
