using Microsoft.Extensions.Hosting;

namespace Nagwag.Bench.Cli.Starting;

/// <summary>
/// Makes the host builder this command line starts on, and the evals' program with it. A settings file that can't be
/// read ends in words that say how to mend it and never in what stands in it.
/// </summary>
/// <remarks>
/// Exception shielding. .NET's own error for a damaged settings file quotes the rest of that file, every key in it, and
/// a crash prints all of an error. So that error stops here, and one that is safe to show whole goes on in its place.
/// </remarks>
public static class BenchHost
{
    /// <summary>
    /// .NET's usual builder with these settings of its own, or with none. Its files are read as it is made.
    /// </summary>
    /// <exception cref="DamagedSettingsException">One of those files can't be read as settings.</exception>
    public static HostApplicationBuilder CreateBuilder(HostApplicationBuilderSettings? settings = null)
    {
        try
        {
            return Host.CreateApplicationBuilder(settings);
        }
        catch (InvalidDataException damaged)
        {
            throw new DamagedSettingsException(damaged);
        }
    }
}
