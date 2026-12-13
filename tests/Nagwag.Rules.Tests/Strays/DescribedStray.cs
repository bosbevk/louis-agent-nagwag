using DescriptionAttribute = System.ComponentModel.DescriptionAttribute;

namespace Nagwag.Rules.Tests.Strays;

/// <summary>An enum outside any Messages namespace with a member that carries a [Description].</summary>
public enum DescribedStray
{
    [Description("Some words")] HasWords
}
