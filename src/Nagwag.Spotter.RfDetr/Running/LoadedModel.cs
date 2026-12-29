using System.Globalization;
using System.Runtime.InteropServices;
using Nagwag.Spotter.RfDetr.Native;
using Nagwag.Spotter.RfDetr.Native.Handles;

namespace Nagwag.Spotter.RfDetr.Running;

/// <summary>
/// The model, compiled for the processor, with the one request and input tensor it is run with. One thread at a time
/// may run it, and it is let go only when no run is on. What it made is freed newest first, so nothing outlives what it
/// leans on; the model is kept as long as the compiled one, since freeing it sooner is untried.
/// </summary>
internal sealed class LoadedModel : IDisposable
{
    /// <summary>How many pixels the square the model takes has each way.</summary>
    public const int Side = 384;

    private const int Colours = 3;
    private const string Processor = "CPU";
    private const string Input = "input";

    private readonly IOpenVinoCalls _calls;
    private readonly Stack<OpenVinoHandle> _made = new();
    private RequestHandle? _request;
    private nint _numbers;
    private float[] _dets = [];
    private float[] _labels = [];

    private LoadedModel(IOpenVinoCalls calls) => _calls = calls;

    /// <summary>Loads the model from its bytes, to run on so many threads and to answer as soon as it can.</summary>
    /// <exception cref="ArgumentOutOfRangeException">There is no thread to run on.</exception>
    /// <exception cref="OpenVinoException">A call failed. What had been made is freed.</exception>
    public static LoadedModel Load(IOpenVinoCalls calls, byte[] bytes, int threads)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(threads, 1);

        var model = new LoadedModel(calls);
        try
        {
            model.Make(bytes, threads);
            return model;
        }
        catch
        {
            model.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Runs the model on the input's numbers, red for every pixel, then green, then blue, and gives its two outputs.
    /// Their numbers are in two arrays the model keeps, so they hold only until the next run.
    /// </summary>
    /// <exception cref="ArgumentException">There are more or fewer numbers than the square has.</exception>
    /// <exception cref="InvalidDataException">An output isn't numbers with a point, or no possible size.</exception>
    /// <exception cref="OpenVinoException">A call failed.</exception>
    public (TensorValues Dets, TensorValues Labels) Run(float[] input)
    {
        ObjectDisposedException.ThrowIf(_request is null, this);
        if (input.Length != Colours * Side * Side)
            throw new ArgumentException(null, nameof(input));

        Marshal.Copy(input, 0, _numbers, input.Length);
        OpenVinoCheck.Call(_calls, () => _calls.Infer(_request.Pointer));
        var dets = TensorReader.Read(_calls, _request, "dets", _dets);
        var labels = TensorReader.Read(_calls, _request, "labels", _labels);
        (_dets, _labels) = (dets.Numbers, labels.Numbers);
        return (dets, labels);
    }

    /// <summary>Frees what was made, newest first.</summary>
    public void Dispose()
    {
        _request = null;
        while (_made.TryPop(out var handle))
            handle.Dispose();
    }

    /// <summary>Makes the engine, the model, the compiled one, the request and its input, keeping each.</summary>
    private void Make(byte[] bytes, int threads)
    {
        var core = Keep(new CoreHandle(OpenVinoCheck.Make(_calls, _calls.CreateCore), _calls));
        var read = Keep(new ModelHandle(
            OpenVinoCheck.Make(_calls, (out nint made) => _calls.ReadModel(core.Pointer, bytes, out made)), _calls));

        (string, string)[] settings =
        [
            ("INFERENCE_NUM_THREADS", threads.ToString(CultureInfo.InvariantCulture)),
            ("PERFORMANCE_HINT", "LATENCY")
        ];
        var compiled = Keep(new CompiledModelHandle(
            OpenVinoCheck.Make(
                _calls,
                (out nint made) => _calls.CompileModel(core.Pointer, read.Pointer, Processor, settings, out made)),
            _calls));

        _request = Keep(new RequestHandle(
            OpenVinoCheck.Make(_calls, (out nint made) => _calls.CreateRequest(compiled.Pointer, out made)), _calls));
        SetInput(_request);
    }

    /// <summary>Makes the input's tensor, finds where its numbers go, and hands it to the request once.</summary>
    private void SetInput(RequestHandle request)
    {
        long[] shape = [1, Colours, Side, Side];
        var input = Keep(new TensorHandle(
            OpenVinoCheck.Make(
                _calls, (out nint made) => _calls.CreateTensor(OpenVinoElement.F32, shape, out made)),
            _calls));
        _numbers = OpenVinoCheck.Make(_calls, (out nint data) => _calls.GetData(input.Pointer, out data));
        OpenVinoCheck.Call(_calls, () => _calls.SetTensor(request.Pointer, Input, input.Pointer));
    }

    /// <summary>Keeps a handle to be freed when this is, and hands it back.</summary>
    private T Keep<T>(T handle)
        where T : OpenVinoHandle
    {
        _made.Push(handle);
        return handle;
    }
}
