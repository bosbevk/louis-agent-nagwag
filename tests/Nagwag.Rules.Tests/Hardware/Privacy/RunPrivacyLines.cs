namespace Nagwag.Rules.Tests.Hardware.Privacy;

/// <summary>Judges one line of a run's file: which kinds of private number or secret it holds.</summary>
internal static class RunPrivacyLines
{
    private const string KeyStart = "-----BEGIN";
    private const string KeyEnd = "PRIVATE KEY-----";
    private const string Removed = "[removed]";
    private const string InterfaceHalf = "ff:fe";
    private const string RadarModel = "HLK-LD24";
    private const string PublicName = "PublicKeyToken";
    private const int PublicDigits = 16;
    private const int AddressLength = 17;
    private const int SerialWordLength = 16;
    private const int ShortestSerial = 8;
    private const int ShortestSecret = 8;
    private const int RadarDigits = 4;

    private static readonly string[] SecretEndings =
        ["token", "password", "secret", "apikey", "api_key", "api-key", "psk"];

    private static readonly (string Kind, Func<string, bool> IsIn)[] Kinds =
    [
        ("an address", HoldsAddress),
        ("a board's serial number", HoldsSerial),
        ("a private key", HoldsPrivateKey),
        ("a secret's setting", HoldsSecret),
        ("a radar's name", HoldsRadarName)
    ];

    /// <summary>Each kind the line holds, once.</summary>
    public static IEnumerable<string> FindKinds(string line) =>
        Kinds.Where(kind => kind.IsIn(line)).Select(kind => kind.Kind);

    /// <summary>Six joined pairs of hex digits, or the half of one that an IPv6 address carries.</summary>
    private static bool HoldsAddress(string line) =>
        Enumerable.Range(0, Math.Max(0, line.Length - AddressLength + 1)).Any(at => IsAddressAt(line, at)) ||
        HoldsInterfaceHalf(line);

    /// <summary>A radar's Bluetooth name, which ends in digits of its own address.</summary>
    private static bool HoldsRadarName(string line) =>
        After(line, RadarModel, StringComparison.OrdinalIgnoreCase).Any(rest =>
        {
            string tail = new(rest.SkipWhile(char.IsAsciiLetterOrDigit).ToArray());
            if (tail.Length <= RadarDigits || tail[0] is not ('_' or '-')) return false;
            return tail.Skip(1).Take(RadarDigits).All(char.IsAsciiHexDigit) &&
                   !IsLetterOrDigit(tail, RadarDigits + 1);
        });

    /// <summary>Six pairs with one joint, not part of anything longer, and not all 00 or all FF.</summary>
    private static bool IsAddressAt(string line, int at)
    {
        char joint = line[at + 2];
        if (joint is not (':' or '-')) return false;
        for (int i = 0; i < AddressLength; i++)
            if (i % 3 == 2 ? line[at + i] != joint : !IsHex(line, at + i))
                return false;

        int end = at + AddressLength;
        if (IsHex(line, at - 1) || IsHex(line, end)) return false;
        if (Is(line, at - 1, joint) && IsPairOnItsOwn(line, at - 3)) return false;
        if (Is(line, end, joint) && IsPairOnItsOwn(line, end + 1)) return false;

        string digits = line.Substring(at, AddressLength).Replace($"{joint}", "").ToUpperInvariant();
        return digits.Trim('0').Length > 0 && digits.Trim('F').Length > 0;
    }

    /// <summary>A further pair, which the end of a word such as MAC is not.</summary>
    private static bool IsPairOnItsOwn(string line, int at) =>
        IsHex(line, at) && IsHex(line, at + 1) && !IsLetterOrDigit(line, at - 1) && !IsLetterOrDigit(line, at + 2);

    /// <summary>The ff:fe that an IPv6 address puts in the middle of a board's own address.</summary>
    private static bool HoldsInterfaceHalf(string line)
    {
        for (int at = line.IndexOf(InterfaceHalf, StringComparison.OrdinalIgnoreCase); at >= 0;
             at = line.IndexOf(InterfaceHalf, at + 1, StringComparison.OrdinalIgnoreCase))
        {
            int end = at + InterfaceHalf.Length;
            bool closesAGroup = IsHex(line, at - 1) || Is(line, at - 1, ':');
            if (closesAGroup && IsHex(line, end) && IsHex(line, end + 1)) return true;
        }

        return false;
    }

    /// <summary>A number after "serial", or a bare word shaped like a board's own.</summary>
    private static bool HoldsSerial(string line) =>
        After(line, "serial", StringComparison.OrdinalIgnoreCase).Any(IsGivenSerial) ||
        Words(line).Any(IsBoardSerial);

    /// <summary>A colon or an equals sign, then 8 to 16 hex digits that end the word, in quotes or not.</summary>
    private static bool IsGivenSerial(string rest)
    {
        string given = StepOverQuote(StepOverNumber(rest).TrimStart()).TrimStart();
        if (!given.StartsWith(':') && !given.StartsWith('=')) return false;

        string value = StepOverQuote(given[1..].TrimStart());
        int digits = value.TakeWhile(char.IsAsciiHexDigit).Count();
        if (digits is < ShortestSerial or > SerialWordLength) return false;

        bool goesOn = IsLetterOrDigit(value, digits) || Is(value, digits, '_');
        return !goesOn && !(Is(value, digits, '.') && IsLetterOrDigit(value, digits + 1));
    }

    /// <summary>"serial number" is the same name as "serial", however the two words are joined.</summary>
    private static string StepOverNumber(string rest)
    {
        string word = rest.Length > 0 && rest[0] is ' ' or '_' or '-' ? rest[1..] : rest;
        return word.StartsWith("number", StringComparison.OrdinalIgnoreCase) ? word["number".Length..] : rest;
    }

    /// <summary>A quote round a name or a value is not part of it.</summary>
    private static string StepOverQuote(string text) =>
        text.StartsWith('"') || text.StartsWith('\'') ? text[1..] : text;

    /// <summary>Sixteen hex digits that start like a board's number and don't end like a memory address.</summary>
    private static bool IsBoardSerial(string word)
    {
        if (word.Length != SerialWordLength || !word.All(char.IsAsciiHexDigit)) return false;
        if (!word.StartsWith("10000000") && !word.StartsWith("00000000")) return false;

        string lastHalf = word[ShortestSerial..].ToLowerInvariant();
        return !lastHalf.StartsWith("0000") && !lastHalf.StartsWith("ffff");
    }

    /// <summary>The first line of a private key.</summary>
    private static bool HoldsPrivateKey(string line) =>
        After(line, KeyStart, StringComparison.Ordinal).Any(rest => rest.Contains(KeyEnd));

    /// <summary>A secret's name given a value, or a Bearer token.</summary>
    private static bool HoldsSecret(string line) =>
        SecretEndings.SelectMany(ending => After(line, ending, StringComparison.OrdinalIgnoreCase))
            .Any(rest => IsSet(rest) && !IsPublicKeyToken(line[..^rest.Length], rest)) ||
        After(line, "Bearer ", StringComparison.Ordinal).Any(IsSecretValue);

    /// <summary>A .NET assembly's public key token, which its errors print and anyone can read.</summary>
    private static bool IsPublicKeyToken(string before, string rest)
    {
        if (!before.EndsWith(PublicName, StringComparison.OrdinalIgnoreCase)) return false;
        if (IsLetterOrDigit(before, before.Length - PublicName.Length - 1) || !rest.StartsWith('=')) return false;

        string value = rest[1..];
        return value.TakeWhile(char.IsAsciiHexDigit).Count() == PublicDigits && !IsLetterOrDigit(value, PublicDigits);
    }

    /// <summary>Whether what follows a secret's name sets it: an equals sign, or a quoted name's colon.</summary>
    private static bool IsSet(string rest)
    {
        string plain = rest.TrimStart();
        if (plain.StartsWith('=')) return IsSecretValue(plain[1..]);
        if (!rest.StartsWith('"') && !rest.StartsWith('\'')) return false;

        string quoted = rest[1..].TrimStart();
        return quoted.StartsWith(':') && IsSecretValue(quoted[1..]);
    }

    /// <summary>Eight characters or more that nobody has taken out, a quoted pass phrase's spaces too.</summary>
    private static bool IsSecretValue(string rest)
    {
        string value = rest.TrimStart();
        if (value.StartsWith('"') || value.StartsWith('\'')) return IsQuotedSecret(value);

        int length = value.TakeWhile(c => !char.IsWhiteSpace(c) && c is not ('"' or '\'' or ',' or ';')).Count();
        return length >= ShortestSecret && !value.StartsWith(Removed, StringComparison.Ordinal);
    }

    /// <summary>What stands up to the closing quote, or the whole line's end when nothing closes it.</summary>
    private static bool IsQuotedSecret(string value)
    {
        int close = value.IndexOf(value[0], 1);
        string inside = close < 0 ? value[1..] : value[1..close];
        return inside.Length >= ShortestSecret && inside != Removed;
    }

    /// <summary>What follows each place the line holds this text.</summary>
    private static IEnumerable<string> After(string line, string text, StringComparison comparison)
    {
        for (int at = line.IndexOf(text, comparison); at >= 0; at = line.IndexOf(text, at + 1, comparison))
            yield return line[(at + text.Length)..];
    }

    /// <summary>The line's runs of letters and digits.</summary>
    private static string[] Words(string line) =>
        new string(line.Select(c => char.IsAsciiLetterOrDigit(c) ? c : ' ').ToArray())
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>Whether the line has this character there, and no if it ends before.</summary>
    private static bool Is(string line, int at, char wanted) => at >= 0 && at < line.Length && line[at] == wanted;

    /// <summary>Whether a hex digit stands there.</summary>
    private static bool IsHex(string line, int at) =>
        at >= 0 && at < line.Length && char.IsAsciiHexDigit(line[at]);

    /// <summary>Whether a word goes on there.</summary>
    private static bool IsLetterOrDigit(string line, int at) =>
        at >= 0 && at < line.Length && char.IsAsciiLetterOrDigit(line[at]);
}
