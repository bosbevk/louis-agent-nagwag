using System.Text;
using System.Xml.Linq;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Eye;
using Nagwag.Packs.Watch.Photos.Showing.Pages;

namespace Nagwag.Bench.Cli.Photos.Viewing;

/// <summary>
/// Several photos on one page for the person's own screen, each under its day and time. The photos are in the page
/// itself, and it may load nothing from anywhere.
/// </summary>
internal static class PhotoPage
{
    /// <summary>What a browser lets the page do: show the pictures in it, and nothing else.</summary>
    private const string Rules = "default-src 'none'; img-src data:; style-src 'unsafe-inline'";

    private const string Style = """
        body { margin: 16px; background: #14171c; color: #f2f4f7; font: 16px sans-serif }
        main { display: grid; grid-template-columns: repeat(auto-fit, minmax(420px, 1fr)); gap: 20px }
        figure { margin: 0 }
        figcaption { padding: 6px 0; font-weight: bold }
        img { width: 100% }
        """;

    /// <summary>The page with these photos, in this order.</summary>
    public static byte[] Write(IReadOnlyList<PagePhoto> photos)
    {
        var page = new XElement("html", new XAttribute("lang", "en"),
            new XElement("head",
                new XElement("meta", new XAttribute("charset", "utf-8")),
                new XElement("meta", new XAttribute("http-equiv", "Content-Security-Policy"),
                    new XAttribute("content", Rules)),
                new XElement("title", MessageText.Format(TypedUserText.PageTitle)),
                new XElement("style", Style)),
            new XElement("body", new XElement("main", photos.Select(Show))));
        return Encoding.UTF8.GetBytes($"<!DOCTYPE html>\n{page.ToString(SaveOptions.DisableFormatting)}");
    }

    private static XElement Show(PagePhoto photo)
    {
        var picture = Convert.ToBase64String((photo.Marked ?? photo.Photo.Jpeg).Span);
        return new XElement("figure",
            new XElement("figcaption", photo.Title),
            new XElement("img", new XAttribute("alt", photo.Title),
                new XAttribute("src", $"data:image/jpeg;base64,{picture}")));
    }
}
