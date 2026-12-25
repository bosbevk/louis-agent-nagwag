using System.Text.Json;
using System.Text.Json.Serialization;
using LouisAgent.SessionStream.Wire.Requests.Approvals;
using Nagwag.Bench.Testing.Evals.Facts;
using Nagwag.Bench.Testing.Evals.Files.Converters;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Pictures;
using Nagwag.Devices.Contract.Tools;

namespace Nagwag.Bench.Testing.Evals.Files;

/// <summary>
/// How an eval file is read: strictly, so a slip in it is an error and never a check that quietly goes.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON goes through records</seealso>
internal static class EvalJson
{
    /// <summary>
    /// The one set of options for an eval file: a name it doesn't know, one it misses, one written twice and a null are
    /// each refused. A null among the things of a list gets past them, and <see cref="EvalFileFaults"/> finds it.
    /// </summary>
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        Converters =
        {
            new WireNameConverter<FactName>(),
            new WireNameConverter<DeviceTool>(),
            new WireNameConverter<ApprovalChoice>(ExpectedCall.Answers),
            new WireNameConverter<EyeScene>(),
            new WireNameConverter<EvalPicture>(),
            new ArgumentConverter()
        },
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true
    };
}
