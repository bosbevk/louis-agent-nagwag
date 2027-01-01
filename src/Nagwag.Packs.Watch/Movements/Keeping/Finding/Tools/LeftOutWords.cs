using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.EventTool;

namespace Nagwag.Packs.Watch.Movements.Keeping.Finding.Tools;

/// <summary>Says in an answer that words of somebody's skin or origin weren't looked for.</summary>
internal static class LeftOutWords
{
    /// <summary>The answer, with that under it when there were such words.</summary>
    public static string AddTo(string answer, EventSearch search) => search.LeftOutOrigin
        ? $"{answer}\n{MessageText.Format(EventToolMessage.ByClothesOnly)}"
        : answer;
}
