using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.People;

namespace Nagwag.Packs.Watch.Photos.Describing.Checking;

/// <summary>Holds what a model says of the people in one photo against what the person finder finds there.</summary>
internal interface IPeopleCheck
{
    /// <summary>
    /// The model's description, without anybody the two don't bear out. It fails as the description does.
    /// </summary>
    /// <param name="photo">The photo.</param>
    /// <param name="picture">The same as the model gets it.</param>
    /// <param name="describe">Has the model describe it.</param>
    /// <param name="stop">What ends it.</param>
    Task<CheckedLook> ReadAsync(EyePhoto photo, PictureToRead picture, Func<Task<LookReading>> describe,
        CancellationToken stop);
}
