using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Movements.Recording.Looker;

namespace Nagwag.Bench.Cli.Photos.Keeping.Index;

/// <summary>What became known of a photo after it was kept.</summary>
/// <param name="Found">What the person finder found in it; none when this says nothing of that.</param>
/// <param name="Looker">What the Looking agent said of it; none likewise.</param>
internal sealed record LateNote(FoundInPhoto? Found, LookerSays? Looker);
