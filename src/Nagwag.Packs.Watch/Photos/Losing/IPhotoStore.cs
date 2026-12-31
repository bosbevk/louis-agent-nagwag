namespace Nagwag.Packs.Watch.Photos.Losing;

/// <summary>Takes in the one photo that is being taken for a watch. Neither call ever throws.</summary>
internal interface IPhotoStore
{
    /// <summary>Stores it, before anybody else has it.</summary>
    Task StoreAsync(EyePhoto photo, CancellationToken stop);

    /// <summary>The Eye took it, and it never got here.</summary>
    void NoteLost(LossCause why);
}
