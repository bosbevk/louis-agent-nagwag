using LouisAgent.Choices;

namespace Nagwag.Bench.Cli.Typing.Words;

/// <summary>Reads whether a whole typed line is one of the program's own words, and which photo it opens.</summary>
internal static class LineWords
{
    /// <summary>What people put around a plain "show it" that changes nothing about it.</summary>
    private static readonly string[] Fillers = ["but", "maar", "please", "asseblief"];

    private static readonly char[] Between = [' ', '.', ',', '!', '?'];

    /// <summary>
    /// The word this line is, if it is one. One that asks for a photo may have a filler or a mark around it, a yes may
    /// end in a full stop, and one that ends the chat or stops it is typed bare.
    /// </summary>
    public static ChatWord? Find(string line)
    {
        var typed = line.Trim();
        var bare = typed.TrimEnd('.');
        if (SettingChoice.TryParse<ChatWord>(bare, out var word) && word is { } known)
            return bare == typed || FindPhoto(known) is not null ? known : null;

        var words = typed.Split(Between, StringSplitOptions.RemoveEmptyEntries)
            .Where(one => !Fillers.Contains(one, StringComparer.OrdinalIgnoreCase));
        return SettingChoice.TryParse<ChatWord>(string.Join(' ', words), out var asked) && asked is { } plain
            && FindPhoto(plain) is WhichPhoto.Newest or WhichPhoto.OfSomebody
                ? plain
                : null;
    }

    /// <summary>Which photo this word asks for; none when it is about something else.</summary>
    public static WhichPhoto? FindPhoto(ChatWord word) => word switch
    {
        ChatWord.ShowMe or ChatWord.WysMy or ChatWord.ShowIt or ChatWord.WysDit or ChatWord.ShowThePhoto
            or ChatWord.OpenIt or ChatWord.OpenThePhoto => WhichPhoto.Newest,
        ChatWord.ShowThePerson or ChatWord.ShowHim or ChatWord.ShowHer or ChatWord.ShowThem => WhichPhoto.OfSomebody,
        ChatWord.Exit or ChatWord.Quiet or ChatWord.Listen => null,
        _ => WhichPhoto.Offered
    };
}
