using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Facing;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Spotting.Stills.Fixed;

/// <summary>
/// Knows the places where an animal stays found, such as a tree that looks like one, and takes what is found there out
/// of the boxes. It remembers them from visit to visit, and goes by place and time alone.
/// </summary>
/// <remarks>It is asked about one photo at a time. A person is never held against any place.</remarks>
/// <param name="limits">When an animal is part of the view.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
internal sealed class FixedAnimals(FixedAnimalLimits limits)
{
    private readonly List<FixedPlace> _places = [];

    /// <summary>The Eye's sentence of where the camera faces while these places hold; none before the first.</summary>
    private string? _said;

    /// <summary>
    /// Learns from what was found on this photo, and gives it back with the animals that are part of the view apart.
    /// </summary>
    public SpotterAnswer TakeOut(SpotterAnswer answer, EyePhoto photo)
    {
        if (answer is not Spotted spotted || photo.TakenAt is not { } takenAt) return answer;

        ForgetAfterATurn(photo.Said);
        _places.RemoveAll(place => place.IsForgottenAt(takenAt));
        List<SpottedBox> animals = [.. spotted.Boxes.Where(box => box.Kind is SpottedKind.Animal)];
        Learn(animals, takenAt);

        List<SpottedBox> fixedOnes = [.. animals.Where(IsPartOfView)];
        return fixedOnes.Count == 0
            ? answer
            : spotted with
            {
                Boxes = [.. spotted.Boxes.Where(box => !fixedOnes.Contains(box))],
                PartOfView = fixedOnes
            };
    }

    /// <summary>
    /// Notes each place something was found at. Each box needs a place of its own, so two drawn round one tree are both
    /// learned, also when one of them often differs.
    /// </summary>
    private void Learn(List<SpottedBox> animals, DateTimeOffset takenAt)
    {
        var free = _places.ToList();
        foreach (var place in _places.Where(place => animals.Exists(place.Holds))) place.NoteFoundAt(takenAt);

        foreach (var box in animals)
        {
            var own = free.Where(place => place.Holds(box)).MaxBy(place => place.CountShare(box));
            if (own is not null) free.Remove(own);
            else _places.Add(new FixedPlace(box, takenAt, limits));
        }
    }

    private bool IsPartOfView(SpottedBox box) => _places.Exists(place => place.IsPartOfView && place.Holds(box));

    /// <summary>Every place is another one once the camera faces elsewhere.</summary>
    private void ForgetAfterATurn(string said)
    {
        if (!CameraAim.IsSaid(said)) return;

        if (_said is not null && CameraAim.HasTurned(_said, said))
        {
            _places.Clear();
            _said = null;
        }

        _said ??= said;
    }
}
