namespace Nagwag.Spotter.RfDetr.Files;

/// <summary>The files the spotter takes, each named in code so no setting can loosen what is checked.</summary>
public static class PinnedFiles
{
    /// <summary>
    /// The model's file, RF-DETR in its smallest size, Nano. Atto, Femto, Pico, XL and 2XL have another licence and may
    /// never take its place.
    /// </summary>
    public static PinnedFile Model { get; } = new(
        "rfdetr-nano.onnx",
        116_622_229,
        "e11ec99d3ce9d63df48bdf000a1aa8b1032f5684843f76449683578f9c1893be");

    /// <summary>
    /// The files that run the model on 64-bit Windows, five of Intel's OpenVINO 2026.5.1, in the order they are loaded:
    /// each before the ones that lean on it.
    /// </summary>
    public static IReadOnlyList<PinnedFile> Runtime { get; } =
    [
        new("tbb12.dll", 337_160, "daf69a8b64d378cc75a60ee55dbcbaa48eadb4cd6d6b470030218222fe7d1179"),
        new("openvino.dll", 17_079_560, "4f16002a72f790cc7be6044b4768947c21b48e58caaf1b311c6917e2ebbfe51e"),
        new("openvino_c.dll", 234_256, "9cae5dfeaa3e62cf18b724a7761ce34ee8b11c0f2f67f6bfdba01806686cda71"),
        new("openvino_onnx_frontend.dll", 5_503_760,
            "7cd8fdb02fdb38fc2a91b559b56805cd5ac443f03ce7f173213eb675eb7391de"),
        new("openvino_intel_cpu_plugin.dll", 48_327_432,
            "e7d705ccdbb48d2acabeb3f264eb0efb70dd73aac63a05dd14fd66c00fcd1e01")
    ];

    /// <summary>
    /// The files that run the model on a graphics card on 64-bit Windows, in the order they are loaded: Microsoft's
    /// DirectML 1.15.4, then two of its ONNX Runtime 1.24.4, whose version is the one of the package we call it with.
    /// </summary>
    public static IReadOnlyList<PinnedFile> Card { get; } =
    [
        new("DirectML.dll", 18_527_776, "9c9e6d822561c6c41b90e6994b3e8857cf1d66dbfb1e0c4c799c7c89b4e92da1"),
        new("onnxruntime_providers_shared.dll", 22_040,
            "265c8daf29637cb259cac8be9f08f2cd45f3883f0f0e4949cbfddd5b4cbec3b6"),
        new("onnxruntime.dll", 17_328_152, "e7eedec6a6f26dc39dc948276a75ef6d2bee3fff944d874ceed0bbd3b97bff40")
    ];
}
