using System.Text;
using Nagwag.Devices.Contract.Speech;

namespace Nagwag.Devices.Contract.Tests.Speech;

/// <summary>
/// A speech sound is only ever a whole WAV of 16-bit mono at 22,050 Hz. Anything else is refused where it comes in, so
/// nobody who holds one has to check it again.
/// </summary>
public class SpeechSoundTests
{
    /// <summary>How many bytes of samples make one second, worked out by hand.</summary>
    private const int OneSecond = 44_100;

    /// <summary>One second of samples gets exactly the header a WAV reader expects, and lasts one second.</summary>
    [Test]
    public void OneSecondOfSamples_GetsItsHeader_AndLastsASecond()
    {
        var samples = Samples(OneSecond);

        var sound = SpeechSound.FromSamples(samples);

        Assert.Multiple(() =>
        {
            Assert.That(sound.Wav.ToArray(), Is.EqualTo(Header().Concat(samples)));
            Assert.That(sound.Duration, Is.EqualTo(TimeSpan.FromSeconds(1)));
        });
    }

    /// <summary>
    /// A good WAV reads as the bytes it was, and stays so when whoever sent it uses the array for something else.
    /// </summary>
    [Test]
    public void AGoodWav_ReadsAsItsOwnBytes_WhateverHappensToTheArray()
    {
        var wav = GoodWav();
        byte[] sent = [.. wav];

        var isRead = SpeechSound.TryRead(wav, out var sound);
        Array.Clear(wav);

        Assert.That(isRead, Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(sound?.Wav.ToArray(), Is.EqualTo(sent));
            Assert.That(sound?.Duration, Is.EqualTo(TimeSpan.FromSeconds(1)));
        });
    }

    /// <summary>A WAV with one thing wrong isn't read, and gives no sound.</summary>
    [TestCaseSource(nameof(WrongWavs))]
    public void AWavWithOneThingWrong_IsNotRead(byte[] wav)
    {
        var isRead = SpeechSound.TryRead(wav, out var sound);

        Assert.Multiple(() =>
        {
            Assert.That(isRead, Is.False);
            Assert.That(sound, Is.Null);
        });
    }

    /// <summary>A sound can't be made of no samples, or of a last sample cut in half.</summary>
    [TestCase(0)]
    [TestCase(3)]
    public void NoSamples_OrHalfASample_IsRefused(int sampleBytes)
    {
        var refusal = Assert.Throws<ArgumentOutOfRangeException>(() =>
            _ = SpeechSound.FromSamples(new byte[sampleBytes]));

        Assert.That(refusal?.ParamName, Is.EqualTo("samples"));
    }

    /// <summary>Samples from outside make the same sound that our own do.</summary>
    [Test]
    public void SamplesFromOutside_MakeTheSameSound()
    {
        var samples = Samples(OneSecond);

        var isMade = SpeechSound.TryFromSamples(samples, out var sound);

        Assert.That(isMade, Is.True);
        Assert.That(sound?.Wav.ToArray(), Is.EqualTo(Header().Concat(samples)));
    }

    /// <summary>From outside, no samples or half a sample is no sound, and nothing is thrown.</summary>
    [TestCase(0)]
    [TestCase(3)]
    public void NoSamplesFromOutside_OrHalfASample_MakeNoSound(int sampleBytes)
    {
        var isMade = SpeechSound.TryFromSamples(new byte[sampleBytes], out var sound);

        Assert.Multiple(() =>
        {
            Assert.That(isMade, Is.False);
            Assert.That(sound, Is.Null);
        });
    }

    /// <summary>
    /// A sound whose end is missing is told from one that is all there, and from something that is no sound at all.
    /// </summary>
    [TestCaseSource(nameof(EndsOfSounds))]
    public void ASoundCutShort_IsToldFromAnyOther(byte[] wav, bool isCutShort) =>
        Assert.That(SpeechSound.IsCutShort(wav), Is.EqualTo(isCutShort));

    /// <summary>
    /// The start of a sound says how many bytes it has in all. Anything that isn't this one kind of sound says nothing.
    /// </summary>
    [TestCaseSource(nameof(StartsOfSounds))]
    public void TheStartOfASound_SaysHowManyBytesItHas(byte[] wav, long? bytes) =>
        Assert.That(SpeechSound.FindPromisedBytes(wav), Is.EqualTo(bytes));

    /// <summary>
    /// Two sounds that say how long they are, and six starts that say nothing. Each of those has one thing wrong, so
    /// nothing but that can be why.
    /// </summary>
    private static IEnumerable<TestCaseData> StartsOfSounds()
    {
        yield return Promise("a whole sound", GoodWav(), 44_144);
        yield return Promise("the start of a longer one", GoodWav()[..100], 44_144);

        yield return Promise("a header without its last byte", Header()[..43], bytes: null);
        yield return Promise("no samples",
            [.. Header().Take(4), 0x24, 0x00, 0x00, 0x00, .. Header()[8..40], 0x00, 0x00, 0x00, 0x00], bytes: null);
        yield return Promise("two bytes less than no samples",
            [.. Header().Take(4), 0x22, 0x00, 0x00, 0x00, .. Header()[8..40], 0xFE, 0xFF, 0xFF, 0xFF], bytes: null);
        yield return Promise("half a sample at the end",
            [.. Header().Take(4), 0x69, 0xAC, 0x00, 0x00, .. Header()[8..40], 0x45, 0xAC, 0x00, 0x00], bytes: null);
        yield return Promise("24,000 Hz", GoodWavBut(24, 0xC0, 0x5D, 0x00, 0x00, 0x80, 0xBB, 0x00, 0x00), bytes: null);
        yield return Promise("a web page", Encoding.ASCII.GetBytes($"<!DOCTYPE html>{new string(' ', 44)}"),
            bytes: null);
    }

    /// <summary>The start of a sound, shown by these words, and how many bytes it says there are, or none.</summary>
    private static TestCaseData Promise(string what, byte[] wav, long? bytes) =>
        new TestCaseData(wav, bytes).SetArgDisplayNames(what, bytes is null ? "says nothing" : $"{bytes}");

    /// <summary>Seven sounds whose end is missing, and six answers that are all there, good or not.</summary>
    private static IEnumerable<TestCaseData> EndsOfSounds()
    {
        yield return CutShort("nothing at all", []);
        yield return CutShort("RI", Encoding.ASCII.GetBytes("RI"));
        yield return CutShort("RIFF and no more", Encoding.ASCII.GetBytes("RIFF"));

        // Its size promises nothing here, so only the missing byte of its header can tell.
        yield return CutShort("a header without its last byte", GoodWavBut(4, 0x00, 0x00, 0x00, 0x00)[..43]);
        yield return CutShort("a header that promises samples", Header());
        yield return CutShort("the last byte missing", GoodWav()[..^1]);
        yield return CutShort("the largest size there is", GoodWavBut(4, 0xFF, 0xFF, 0xFF, 0xFF));

        yield return AllThere("a good sound", GoodWav());
        yield return AllThere("a header that promises no sample",
            [.. Header().Take(4), 0x24, 0x00, 0x00, 0x00, .. Header()[8..40], 0x00, 0x00, 0x00, 0x00]);
        yield return AllThere("two bytes too many", [.. GoodWav(), 0x00, 0x00]);
        yield return AllThere("24,000 Hz", GoodWavBut(24, 0xC0, 0x5D, 0x00, 0x00, 0x80, 0xBB, 0x00, 0x00));
        yield return AllThere("a short web page", Encoding.ASCII.GetBytes("<html>"));
        yield return AllThere("a longer web page", Encoding.ASCII.GetBytes($"<!DOCTYPE html>{new string(' ', 44)}"));
    }

    /// <summary>A sound whose end is missing, shown by these words.</summary>
    private static TestCaseData CutShort(string what, byte[] wav) =>
        new TestCaseData(wav, true).SetArgDisplayNames(what, "cut short");

    /// <summary>An answer that is all there, shown by these words.</summary>
    private static TestCaseData AllThere(string what, byte[] wav) =>
        new TestCaseData(wav, false).SetArgDisplayNames(what, "all there");

    /// <summary>
    /// The good WAV with one thing changed each time, so nothing but that one thing can be why it is refused.
    /// </summary>
    private static IEnumerable<TestCaseData> WrongWavs()
    {
        yield return Wrong("nothing at all", []);

        // Its header honestly promises no samples, so only their absence is wrong.
        yield return Wrong("a header and no sample",
            [.. Header().Take(4), 0x24, 0x00, 0x00, 0x00, .. Header()[8..40], 0x00, 0x00, 0x00, 0x00]);

        // Its header honestly promises 44,101 bytes, so only the half sample is wrong.
        yield return Wrong("half a sample at the end",
            [.. Header().Take(4), 0x69, 0xAC, 0x00, 0x00, .. Header()[8..40], 0x45, 0xAC, 0x00, 0x00,
                .. Samples(OneSecond + 1)]);

        yield return Wrong("a sample more promised than sent", [.. Header(), .. Samples(OneSecond - 2)]);
        yield return Wrong("a sample more sent than promised", [.. Header(), .. Samples(OneSecond + 2)]);

        // Each of these three is an honest header of another format: the rate, the channels or the bits, with the
        // bytes a second and the bytes a sample that go with it.
        yield return Wrong("24,000 Hz", GoodWavBut(24, 0xC0, 0x5D, 0x00, 0x00, 0x80, 0xBB, 0x00, 0x00));
        yield return Wrong("stereo",
            GoodWavBut(22, 0x02, 0x00, 0x22, 0x56, 0x00, 0x00, 0x88, 0x58, 0x01, 0x00, 0x04, 0x00));
        yield return Wrong("8-bit", GoodWavBut(28, 0x22, 0x56, 0x00, 0x00, 0x01, 0x00, 0x08, 0x00));

        yield return Wrong("not RIFF", GoodWavBut(0, 0x52, 0x49, 0x46, 0x58));
    }

    /// <summary>One wrong WAV, shown by what is wrong with it.</summary>
    private static TestCaseData Wrong(string what, byte[] wav) => new TestCaseData(wav).SetArgDisplayNames(what);

    /// <summary>The good WAV with these bytes written over it from here on.</summary>
    private static byte[] GoodWavBut(int from, params byte[] bytes)
    {
        var wav = GoodWav();
        bytes.CopyTo(wav, from);
        return wav;
    }

    /// <summary>One second of sound as a WAV, whole and in the one format.</summary>
    private static byte[] GoodWav() => [.. Header(), .. Samples(OneSecond)];

    /// <summary>The header of one second of sound, written out by hand from the WAV format.</summary>
    private static byte[] Header() =>
    [
        0x52, 0x49, 0x46, 0x46, // RIFF
        0x68, 0xAC, 0x00, 0x00, // 44,136 bytes follow this number
        0x57, 0x41, 0x56, 0x45, // WAVE
        0x66, 0x6D, 0x74, 0x20, // "fmt "
        0x10, 0x00, 0x00, 0x00, // 16 bytes say the format
        0x01, 0x00, // plain samples
        0x01, 0x00, // mono
        0x22, 0x56, 0x00, 0x00, // 22,050 samples a second
        0x44, 0xAC, 0x00, 0x00, // 44,100 bytes a second
        0x02, 0x00, // 2 bytes a sample
        0x10, 0x00, // 16 bits
        0x64, 0x61, 0x74, 0x61, // data
        0x44, 0xAC, 0x00, 0x00 // 44,100 bytes of samples
    ];

    /// <summary>This many bytes of samples, each unlike the one beside it, so a byte lost or moved shows.</summary>
    private static byte[] Samples(int bytes) => [.. Enumerable.Range(0, bytes).Select(at => (byte)(at % 251))];
}
