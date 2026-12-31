namespace Nagwag.Spotter.RfDetr.Native;

/// <summary>What a tensor's numbers are, of Intel's <c>ov_element_type_e</c> the one we use.</summary>
internal enum OpenVinoElement
{
    /// <summary>Not yet settled.</summary>
    Dynamic = 0,

    /// <summary>A number with a point, four bytes long.</summary>
    F32 = 4
}
