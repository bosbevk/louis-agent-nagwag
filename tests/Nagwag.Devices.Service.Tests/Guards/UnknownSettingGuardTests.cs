using System.Text;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Hosting.Composition;
using Nagwag.Devices.Service.Settings.Bench;
using Nagwag.Devices.Service.Tests.Hosting;

namespace Nagwag.Devices.Service.Tests.Guards;

/// <summary>
/// A setting in one of the service's own sections that nothing takes, or that is one value where a group belongs,
/// stops the start in words that name its whole key and never its value. A setting spelled as it is, in any case, goes
/// on.
/// </summary>
public sealed class UnknownSettingGuardTests
{
    /// <summary>The constant an options type names its section with.</summary>
    private const string SectionConstant = "Section";

    /// <summary>A name no setting of the service has.</summary>
    private const string Misspelt = "Misspelt";

    /// <summary>A value no refusal may show.</summary>
    private const string Value = "not-to-be-shown";

    /// <summary>
    /// A misspelt key stops the program as it starts, in each section a loose read once dropped it from.
    /// </summary>
    [TestCase("Controller:SweepDwel")]
    [TestCase("Device:Aria")]
    [TestCase("Health:RefreshPeriud")]
    [TestCase("Lights:HistoryFoldr")]
    [TestCase("OrderlyStop:Dedline")]
    [TestCase("Presence:ReadDedline")]
    [TestCase("Qualification:Dedline")]
    public async Task AMisspeltKey_StopsTheStart_NamingIt(string key)
    {
        var refusal = await RefusalOfAStartAsync($"--{key}={Value}");

        Assert.That(refusal, Is.EqualTo(NothingTakes(key)));
    }

    /// <summary>
    /// Under every section but the bench's, each of its groups and each of its single values, a key nothing takes is
    /// refused by the composition and by the builder alike. They come from the options types, so a new one is held by
    /// itself, and a device with no lights is held on their section too.
    /// </summary>
    [TestCaseSource(nameof(AStrayKeyAtEveryPlace))]
    public void AKeyNothingTakes_StopsTheCompositionAndTheBuild_NamingIt(string key)
    {
        var composed = RefusalOf(Json(key, $"\"{Value}\""));
        var built = RefusalOfABuild(Json(key, $"\"{Value}\""));

        Assert.Multiple(() =>
        {
            Assert.That(composed, Is.EqualTo(NothingTakes(key)));
            Assert.That(built, Is.EqualTo(NothingTakes(key)));
        });
    }

    /// <summary>The places tried come from every section there is but the bench's, groups among them.</summary>
    [Test]
    public void TheKeysTried_ComeFromEverySectionButTheBenchs()
    {
        var keys = AStrayKeyAtEveryPlace().ToList();

        Assert.That(keys, Is.SupersetOf(new[] { $"Camera:Pan:{Misspelt}", $"Health:RefreshPeriod:{Misspelt}" }));
        Assert.That(keys.Select(key => key.Split(':')[0]).Distinct().Append("Bench"),
            Is.EquivalentTo(OptionsTypes().Select(SectionOf)));
    }

    /// <summary>
    /// A value written where a whole section or a group belongs fills nothing, so it is refused in words of its own:
    /// the name may well be a right one. A name two sources spell is told in either one's case.
    /// </summary>
    [TestCase("Health")]
    [TestCase("Camera:Pan")]
    [TestCase("DEVICE")]
    public void AValueWhereAGroupBelongs_IsRefused(string key) =>
        Assert.That(RefusalOfABuild(Json(key, $"\"{Value}\"")), Is.EqualTo(OneValueStandsAt(key)).IgnoreCase);

    /// <summary>Another tool's variable of a section's name is one value where a group belongs.</summary>
    [Test]
    [NonParallelizable]
    public void AnEnvironmentVariableOfASectionsName_IsRefusedAsOneValue()
    {
        const string variable = "DEVICE";
        var left = Environment.GetEnvironmentVariable(variable);
        Environment.SetEnvironmentVariable(variable, Value);
        try
        {
            var refusal = RefusalOfABuild(new MemoryStream("{}"u8.ToArray()));

            Assert.That(refusal, Is.EqualTo(OneValueStandsAt(variable)).IgnoreCase);
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, left);
        }
    }

    /// <summary>A section's name in another case is still that section, and its keys are still checked.</summary>
    [Test]
    public void AMisspeltKeyInAnotherCase_IsRefused()
    {
        const string key = "health:refreshperiud";

        var composed = RefusalOf(Json(key, $"\"{Value}\""));
        var built = RefusalOfABuild(Json(key, $"\"{Value}\""));

        Assert.Multiple(() =>
        {
            Assert.That(composed, Is.EqualTo(NothingTakes(key)).IgnoreCase);
            Assert.That(built, Is.EqualTo(NothingTakes(key)).IgnoreCase);
        });
    }

    /// <summary>
    /// A time written as an object is a key nothing takes, over a file that gives the time as text too, where .NET
    /// would keep the text's and say nothing.
    /// </summary>
    [Test]
    public void ATimeWrittenAsAnObject_IsRefused() =>
        Assert.That(RefusalOfABuild(Json("Health:CheckDeadline:Seconds", "2")),
            Is.EqualTo(NothingTakes("Health:CheckDeadline:Seconds")));

    /// <summary>A number the options only work out is no setting, though .NET would take the key and drop it.</summary>
    [Test]
    public void AWorkedOutProperty_IsNoSetting() =>
        Assert.That(RefusalOfABuild(Json("Controller:LongestReadingGap", "\"00:00:01\"")),
            Is.EqualTo(NothingTakes("Controller:LongestReadingGap")));

    /// <summary>A setting spelled as it is, in whatever case, is one the service takes.</summary>
    [TestCase("presencewiring:heatsensorpin", "17")]
    [TestCase("CAMERA:PAN:MINDEGREES", "-10")]
    [TestCase("lights:historyfolder", "\"history\"")]
    public void ASettingInAnyCase_Passes(string key, string value) =>
        Assert.Multiple(() =>
        {
            Assert.That(RefusalOf(Json(key, value)), Is.Null);
            Assert.That(RefusalOfABuild(Json(key, value)), Is.Null);
        });

    /// <summary>
    /// A key that nothing takes under every section but the bench's, under each of its groups, and under each of its
    /// single values.
    /// </summary>
    private static IEnumerable<string> AStrayKeyAtEveryPlace() =>
        OptionsTypes()
            .Where(type => type != typeof(BenchOptions))
            .SelectMany(type => PlacesIn(type, SectionOf(type)!))
            .Select(place => $"{place}:{Misspelt}");

    /// <summary>This place and every setting beneath it that .NET fills on this type.</summary>
    private static IEnumerable<string> PlacesIn(Type type, string under) =>
        type.GetProperties().Where(property => property.CanWrite).SelectMany(property =>
        {
            var key = $"{under}:{property.Name}";
            var isAGroup = property.PropertyType.IsClass && property.PropertyType != typeof(string);
            return isAGroup ? PlacesIn(property.PropertyType, key) : [key];
        }).Prepend(under);

    /// <summary>Every type of the service that names a section of the settings.</summary>
    private static IEnumerable<Type> OptionsTypes() =>
        typeof(CompositionOptions).Assembly.GetTypes().Where(type => SectionOf(type) is not null);

    /// <summary>The section a type names, or none.</summary>
    private static string? SectionOf(Type type) =>
        type.GetField(SectionConstant)?.GetRawConstantValue() as string;

    /// <summary>
    /// What the program composed with this argument is refused with, as it composes, builds or starts, on one line, or
    /// nothing when it starts.
    /// </summary>
    private static async Task<string?> RefusalOfAStartAsync(string argument)
    {
        try
        {
            string[] args = CompleteCamera.Arguments([argument]);
            await using var service = CameraComposition.Compose(args, new PretendEventFlow())
                .WithWebHost(web => web.UseTestServer())
                .Build();
            InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);
            await service.StartAsync();
            return null;
        }
        catch (InvalidOperationException refusal)
        {
            return refusal.Message.ReplaceLineEndings(" ");
        }
    }

    /// <summary>What the composition says when it refuses these settings, on one line, or nothing.</summary>
    private static string? RefusalOf(Stream json)
    {
        try
        {
            CompositionOptions.From(new ConfigurationBuilder().AddJsonStream(json).Build());
            return null;
        }
        catch (InvalidOperationException refusal)
        {
            return refusal.Message.ReplaceLineEndings(" ");
        }
    }

    /// <summary>
    /// What a device put together by hand, with no composition to look, is refused with as it is built with these
    /// settings over its own, or nothing.
    /// </summary>
    private static string? RefusalOfABuild(Stream json)
    {
        var builder = CompleteCamera.Create(new PretendCamera()).WithWebHost(web => web.UseTestServer());
        ((IConfigurationBuilder)builder.Configuration).AddJsonStream(json);
        try
        {
            // Nothing was started, so letting it go is all there is to do.
            builder.Build().DisposeAsync().AsTask().GetAwaiter().GetResult();
            return null;
        }
        catch (InvalidOperationException refusal)
        {
            return refusal.Message.ReplaceLineEndings(" ");
        }
    }

    /// <summary>
    /// How a setting nothing takes is refused, on one line and written out here so the words can't change unseen.
    /// </summary>
    private static string NothingTakes(string key) =>
        $"""
         No setting takes {key}, so the device service did not start: what is written there would change nothing and
         say nothing. Check its name and where it stands, or take it out.
         """.ReplaceLineEndings(" ");

    /// <summary>How one value where a group belongs is refused, on one line, written out here too.</summary>
    private static string OneValueStandsAt(string key) =>
        $"""
         One value stands at {key}, where a group of settings belongs, so the device service did not start. An
         environment variable of that name does this too. Take it out, or write the setting under it that was meant.
         """.ReplaceLineEndings(" ");

    /// <summary>JSON that gives this whole key this value, written as JSON, and holds nothing else.</summary>
    private static MemoryStream Json(string key, string value)
    {
        var json = key.Split(':').Reverse().Aggregate(value, (inner, name) => $$"""{ "{{name}}": {{inner}} }""");
        return new MemoryStream(Encoding.UTF8.GetBytes(json));
    }
}
