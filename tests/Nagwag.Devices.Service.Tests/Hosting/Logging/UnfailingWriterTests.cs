using System.Text;
using Nagwag.Devices.Service.Hosting.Logging;

namespace Nagwag.Devices.Service.Tests.Hosting.Logging;

/// <summary>
/// The writer round the program's output: however it is written to, a failure under it reaches nobody, and what the
/// output can take reaches it as it was given.
/// </summary>
public sealed class UnfailingWriterTests
{
    /// <summary>
    /// Every way in is held at once, since one left open is enough for .NET's logger to give up its queue.
    /// </summary>
    [Test]
    public void AFailureUnderIt_ReachesNobody_HoweverItIsWrittenTo()
    {
        var writer = new UnfailingWriter(new BrokenOutput());

        Assert.Multiple(() =>
        {
            Assert.That(() => writer.Write('a'), Throws.Nothing, "a character");
            Assert.That(() => writer.Write("text"), Throws.Nothing, "a text");
            Assert.That(() => writer.Write(['a', 'b'], 0, 2), Throws.Nothing, "an array");
            Assert.That(() => writer.Write("text".AsSpan()), Throws.Nothing, "a span");
            Assert.That(() => writer.WriteLine("line"), Throws.Nothing, "a line");
            Assert.That(() => writer.WriteAsync("text"), Throws.Nothing, "a text, awaited");
            Assert.That(() => writer.Flush(), Throws.Nothing, "a flush");
            Assert.That(() => writer.FlushAsync(), Throws.Nothing, "a flush, awaited");
        });
    }

    /// <summary>
    /// Each text goes through in one piece, since the console sends every piece on by itself, and a line ends as the
    /// output's own lines do.
    /// </summary>
    [Test]
    public void WhatItIsGiven_ReachesTheOutputInOnePiece_WithItsOwnLineEnding()
    {
        var output = new PiecesOutput { NewLine = "|" };
        var writer = new UnfailingWriter(output);

        writer.Write('a');
        writer.Write("text");
        writer.Write(['x', 'b', 'c', 'x'], 1, 2);
        writer.WriteLine("line");

        Assert.That(output.Pieces, Is.EqualTo(["a", "text", "bc", "line", "|"]));
        Assert.That(writer.Encoding, Is.SameAs(output.Encoding));
    }

    /// <summary>An output that can do nothing at all, as one on a full card.</summary>
    private sealed class BrokenOutput : TextWriter
    {
        /// <summary>Any encoding does, since nothing is ever written.</summary>
        public override Encoding Encoding => Encoding.UTF8;

        /// <summary>Fails, whatever it is given.</summary>
        public override void Write(char value) => throw new IOException("no space left");

        /// <summary>Fails too.</summary>
        public override void Flush() => throw new IOException("no space left");
    }

    /// <summary>An output that keeps each piece it was given.</summary>
    private sealed class PiecesOutput : TextWriter
    {
        /// <summary>One nobody has by default.</summary>
        public override Encoding Encoding => Encoding.Latin1;

        /// <summary>What it was given, piece by piece.</summary>
        public List<string> Pieces { get; } = [];

        /// <summary>Keeps one character as a piece.</summary>
        public override void Write(char value) => Pieces.Add(value.ToString());

        /// <summary>Keeps these characters as one piece.</summary>
        public override void Write(ReadOnlySpan<char> buffer) => Pieces.Add(buffer.ToString());
    }
}
