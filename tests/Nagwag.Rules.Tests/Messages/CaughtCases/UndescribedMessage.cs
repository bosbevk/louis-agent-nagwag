namespace Nagwag.Rules.Tests.Messages.CaughtCases;

/// <summary>An enum in a Messages namespace that carries no [Description] at all, which must still be picked.</summary>
public enum UndescribedMessage
{
    HasNoText
}
