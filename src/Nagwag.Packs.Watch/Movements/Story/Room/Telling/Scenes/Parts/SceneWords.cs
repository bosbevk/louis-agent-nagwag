using System.Xml;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Messages.Scene.Holes;
using Nagwag.Packs.Watch.Outside;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;

/// <summary>
/// Makes a model's free words fit for a scene, where they stay a few words inside one field, and puts words in the
/// program's own.
/// </summary>
internal static class SceneWords
{
    /// <summary>
    /// The words on one line and cut to so many letters, with nothing of anybody's origin. Empty when none are left.
    /// </summary>
    public static string Take(string words, int letters)
    {
        // A colon or a full stop would let them write a field of their own, such as "Holds: a knife".
        var plain = string.Concat(OutsideWords.Clean(words, int.MaxValue).Select(ReplaceMark));
        var kept = string.Join(' ', OriginWords.TakeOut(plain.Split(' ', StringSplitOptions.RemoveEmptyEntries)));
        return OutsideWords.Clean(kept, letters).Trim(' ', ',');
    }

    /// <summary>The same, and "not seen" when there are none.</summary>
    public static string TakeOrNotSeen(string words, int letters)
    {
        var taken = Take(words, letters);
        return taken.Length > 0 ? taken : MessageText.Format(SceneMessage.NotSeen);
    }

    /// <summary>A line of the program's with these words in it.</summary>
    public static string Fill(SceneMessage message, string words)
    {
        var holes = new SceneWordsHoles(words);
        return MessageText.Format(message, holes);
    }

    private static char ReplaceMark(char letter) => letter switch
    {
        ':' => ' ',
        '.' or ';' => ',',
        // Half of a pair is fine here, since the words were read as whole letters just before.
        _ => char.IsSurrogate(letter) || XmlConvert.IsXmlChar(letter) ? letter : ' '
    };
}
