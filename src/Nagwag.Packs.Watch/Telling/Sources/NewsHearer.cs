using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Movements.Hearing;
using Nagwag.Packs.Watch.Noticing;

namespace Nagwag.Packs.Watch.Telling.Sources;

/// <summary>Tells a program the news in all that happens beside its chat, in the order it happened.</summary>
/// <param name="source">Makes the news.</param>
/// <param name="tell">Gets each. The next ask of the Eye waits for it, so it must be quick.</param>
internal sealed class NewsHearer(NewsSource source, Action<News> tell) : IEventHearer
{
    /// <inheritdoc />
    public void Hear(Notice notice)
    {
        foreach (var news in source.Hear(notice)) tell(news);
    }

    /// <inheritdoc />
    public void Hear(PhotoUse use) => tell(source.Hear(use));

    /// <inheritdoc />
    public void HearTheEnd() => tell(source.HearTheEnd());

    /// <inheritdoc />
    public void HearAnotherEye() => tell(source.HearAnotherEye());
}
