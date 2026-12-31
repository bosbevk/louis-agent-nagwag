using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Testing.Spotting;

namespace Nagwag.Spotter.RfDetr.Tests.Spotting;

/// <summary>The spotter with the model behind it keeps the contract every spotter keeps.</summary>
public sealed class RfDetrSpotterContractTests
{
    /// <summary>What every spotter does, over an interface with no runtime and a real night photo.</summary>
    [TestCaseSource(typeof(SpotterContract), nameof(SpotterContract.Cases))]
    public async Task ItKeepsTheContract(Func<ISpotter, PictureToRead, Task> check)
    {
        using var rig = new SpotterRig();

        await check(rig.Spotter, SpotterRig.Photo);
    }
}
