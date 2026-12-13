using DescriptionAttribute = System.ComponentModel.DescriptionAttribute;
using LouisAgent.Abstractions.Messages;

namespace Nagwag.Rules.Tests.Messages.CaughtCases;

/// <summary>A message whose holes record lacks one of its template's holes, so only the holes check names it.</summary>
public enum WrongHolesMessage
{
    [Description("The tool {Name} stopped at {Step}.")]
    [Holes(typeof(WrongHoles))]
    LacksAHole
}
