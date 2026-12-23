using System.Text;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Measurements;

/// <summary>
/// Writes a bench run's readings to its one <c>measurements.csv</c>, for every case and sampler of the run at once.
/// </summary>
public sealed class BenchMeasurements
{
    /// <summary>The file's first line, which the rules on a run's evidence hold it to.</summary>
    internal const string Header = "case_id,repeat,utc,instrument,unit,expected,observed,deviation,verdict";

    /// <summary>The variable that names the run's folder.</summary>
    private const string FolderVariable = "NAGWAG_BENCH_OUT";

    private const string FileName = "measurements.csv";

    private readonly Lock _gate = new();
    private readonly Func<string, string?> _readVariable;
    private readonly Action<string, FileMode, string> _write;

    /// <summary>The run's file, once this writer has made it.</summary>
    private string? _file;

    /// <summary>Why the run's file takes no more rows, once it doesn't.</summary>
    private string? _refusal;

    /// <summary>A writer that is told how to read a variable, and how to put a text in a file.</summary>
    internal BenchMeasurements(Func<string, string?> readVariable, Action<string, FileMode, string> write)
    {
        _readVariable = readVariable;
        _write = write;
    }

    /// <summary>The run's own writer, into the folder this process was started with.</summary>
    public static BenchMeasurements ForTheRun { get; } = new(Environment.GetEnvironmentVariable, WriteToDisk);

    /// <summary>
    /// Adds one reading to the run's file, or throws when it can't be kept there. Once a write has failed, every later
    /// reading of the run is refused too.
    /// </summary>
    public void Append(MeasurementRow row)
    {
        string line = row.WriteAsLine();

        // Whether the file is made is asked and answered under the lock, so two first rows never both bring a header.
        lock (_gate)
        {
            if (_refusal is not null) throw new IOException(_refusal);

            if (_file is null) _file = MakeTheFile(line);
            else Write(_file, FileMode.Append, line);
        }
    }

    /// <summary>Puts the text in the file in one go, and lets the file go again.</summary>
    internal static void WriteToDisk(string file, FileMode mode, string text)
    {
        // With no buffer the whole text is handed over in this one write, so what fails is thrown here.
        using var stream = new FileStream(file, mode, FileAccess.Write, FileShare.Read, bufferSize: 0);
        stream.Write(Encoding.UTF8.GetBytes(text));
    }

    /// <summary>Makes the run's file with the header and its first row, and says where it is.</summary>
    private string MakeTheFile(string firstLine)
    {
        string? folder = _readVariable(FolderVariable);
        if (!Directory.Exists(folder))
            throw new DirectoryNotFoundException($"{FolderVariable} names no folder that is there: '{folder}'");

        // Once refused the run stays refused, even if that file is taken away, since some of its rows are lost by then.
        string file = Path.Combine(folder, FileName);
        if (File.Exists(file))
        {
            _refusal = $"{file} was there before this run's first row, and one folder holds one run";
            throw new IOException(_refusal);
        }

        Write(file, FileMode.CreateNew, $"{Header}\n{firstLine}");
        return file;
    }

    /// <summary>Writes to the run's file, and lets a failure end the run's rows.</summary>
    private void Write(string file, FileMode mode, string text)
    {
        try
        {
            _write(file, mode, text);
        }
        catch
        {
            // Part of the text may be on the disk, and a later row would be glued onto it.
            _refusal = $"a row couldn't be written to {file}, so it takes no more; start the run again in a new folder";
            throw;
        }
    }
}
