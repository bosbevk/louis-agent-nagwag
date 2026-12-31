using System.Runtime.InteropServices;
using Nagwag.Spotter.RfDetr.Native;

namespace Nagwag.Spotter.RfDetr.Tests.Running;

/// <summary>
/// Intel's interface with nothing behind it: it notes each call, hands out pointers of its own, keeps a tensor's
/// numbers in real memory, and fails where a test says so.
/// </summary>
internal sealed class FakeOpenVino : IOpenVinoCalls, IDisposable
{
    private readonly List<string> _log = [];
    private readonly Dictionary<nint, (OpenVinoElement Element, long[] Shape, nint Data)> _tensors = [];
    private readonly List<nint> _memory = [];
    private readonly TaskCompletionSource _coreFreed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private nint _last;

    /// <summary>Ends when the engine is freed, which is the last thing let go.</summary>
    public Task CoreFreed => _coreFreed.Task;

    /// <summary>Each call, in order, with the pointer it freed where it frees one.</summary>
    public IReadOnlyList<string> Log => _log;

    /// <summary>The name of the call that fails, or none.</summary>
    public string? FailsAt { get; set; }

    /// <summary>The text Intel would have of that fault.</summary>
    public string? ErrorText { get; set; }

    /// <summary>What each output holds: what its numbers are, its shape and the numbers.</summary>
    public Dictionary<string, (OpenVinoElement Element, long[] Shape, float[] Numbers)> Outputs { get; } = new()
    {
        ["dets"] = (OpenVinoElement.F32, [1, 2, 4], [1, 2, 3, 4, 5, 6, 7, 8]),
        ["labels"] = (OpenVinoElement.F32, [1, 2, 1], [9, 10])
    };

    /// <summary>What a test does while the model runs, or nothing.</summary>
    public Action? OnInfer { get; set; }

    /// <summary>What the input tensor held when the model last ran.</summary>
    public float[] RanOn { get; private set; } = [];

    /// <summary>The device and settings the model was compiled with.</summary>
    public string Compiled { get; private set; } = "";

    private nint _input;

    /// <inheritdoc />
    public OpenVinoStatus CreateCore(out nint core) => Make(nameof(CreateCore), out core);

    /// <inheritdoc />
    public void FreeCore(nint core)
    {
        _log.Add("FreeCore");
        _coreFreed.TrySetResult();
    }

    /// <inheritdoc />
    public OpenVinoStatus ReadModel(nint core, byte[] bytes, out nint model) => Make(nameof(ReadModel), out model);

    /// <inheritdoc />
    public void FreeModel(nint model) => _log.Add("FreeModel");

    /// <inheritdoc />
    public OpenVinoStatus CompileModel(
        nint core, nint model, string device, IReadOnlyList<(string Key, string Value)> settings, out nint compiled)
    {
        Compiled = device + " " + string.Join(" ", settings.Select(setting => setting.Key + "=" + setting.Value));
        return Make(nameof(CompileModel), out compiled);
    }

    /// <inheritdoc />
    public void FreeCompiledModel(nint compiled) => _log.Add("FreeCompiledModel");

    /// <inheritdoc />
    public OpenVinoStatus CreateRequest(nint compiled, out nint request) => Make(nameof(CreateRequest), out request);

    /// <inheritdoc />
    public void FreeRequest(nint request) => _log.Add("FreeRequest");

    /// <inheritdoc />
    public OpenVinoStatus SetTensor(nint request, string name, nint tensor)
    {
        _input = tensor;
        _log.Add("SetTensor " + name);
        return StatusOf(nameof(SetTensor));
    }

    /// <inheritdoc />
    public OpenVinoStatus Infer(nint request)
    {
        _log.Add(nameof(Infer));
        if (_tensors.TryGetValue(_input, out var tensor))
        {
            RanOn = new float[tensor.Shape.Aggregate(1L, (all, side) => all * side)];
            Marshal.Copy(tensor.Data, RanOn, 0, RanOn.Length);
        }

        OnInfer?.Invoke();
        return StatusOf(nameof(Infer));
    }

    /// <inheritdoc />
    public OpenVinoStatus GetTensor(nint request, string name, out nint tensor)
    {
        var (element, shape, numbers) = Outputs[name];
        var status = Make(nameof(GetTensor), out tensor);
        _tensors[tensor] = (element, shape, Keep(numbers));
        return status;
    }

    /// <inheritdoc />
    public OpenVinoStatus CreateTensor(OpenVinoElement element, long[] shape, out nint tensor)
    {
        var status = Make(nameof(CreateTensor), out tensor);
        _tensors[tensor] = (element, shape, Keep(new float[shape.Aggregate(1L, (all, side) => all * side)]));
        return status;
    }

    /// <inheritdoc />
    public OpenVinoStatus GetData(nint tensor, out nint data)
    {
        data = _tensors.TryGetValue(tensor, out var kept) ? kept.Data : nint.Zero;
        _log.Add(nameof(GetData));
        return StatusOf(nameof(GetData));
    }

    /// <inheritdoc />
    public OpenVinoStatus GetElement(nint tensor, out OpenVinoElement element)
    {
        element = _tensors[tensor].Element;
        return StatusOf(nameof(GetElement));
    }

    /// <inheritdoc />
    public OpenVinoStatus GetShape(nint tensor, out long[] shape)
    {
        shape = _tensors[tensor].Shape;
        return StatusOf(nameof(GetShape));
    }

    /// <inheritdoc />
    public void FreeTensor(nint tensor) => _log.Add("FreeTensor");

    /// <inheritdoc />
    public string? TakeLastError()
    {
        _log.Add(nameof(TakeLastError));
        return ErrorText;
    }

    /// <summary>Gives back the memory the tensors' numbers were in.</summary>
    public void Dispose()
    {
        foreach (var memory in _memory)
            Marshal.FreeHGlobal(memory);
        _memory.Clear();
    }

    /// <summary>Notes a call that makes something, and gives it a pointer of its own unless it fails.</summary>
    private OpenVinoStatus Make(string call, out nint made)
    {
        _log.Add(call);
        var status = StatusOf(call);
        made = status == OpenVinoStatus.Ok ? ++_last : nint.Zero;
        return status;
    }

    /// <summary>A fault at the call a test named, and good at every other.</summary>
    private OpenVinoStatus StatusOf(string call) =>
        call == FailsAt ? OpenVinoStatus.GeneralError : OpenVinoStatus.Ok;

    /// <summary>Puts numbers into memory that is given back with this.</summary>
    private nint Keep(float[] numbers)
    {
        var memory = Marshal.AllocHGlobal(numbers.Length * sizeof(float));
        Marshal.Copy(numbers, 0, memory, numbers.Length);
        _memory.Add(memory);
        return memory;
    }
}
