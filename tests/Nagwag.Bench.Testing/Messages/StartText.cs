// NUnit, which this whole library uses, has an attribute of the same name.
using DescriptionAttribute = System.ComponentModel.DescriptionAttribute;

namespace Nagwag.Bench.Testing.Messages;

/// <summary>Why a test may not start the bench's command line as it asked.</summary>
public enum StartText
{
    [Description("""
        This start would keep its photos outside the test's own folder, where a person's own are. Make it with
        BenchProgram.PrepareStart, and take none of its KeptPhotos settings away.
        """)]
    StrayPhotos
}
