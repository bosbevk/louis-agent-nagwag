namespace Nagwag.Packs.Watch.Movements.Keeping.Finding;

/// <summary>How looking something up in the kept events went.</summary>
public enum EventLookUp
{
    /// <summary>It was read.</summary>
    Read,

    /// <summary>No event has that name.</summary>
    NoSuchEvent,

    /// <summary>It is there and can't be read now, or is damaged.</summary>
    CantBeRead,

    /// <summary>It has no drawing that may be given.</summary>
    NoDrawing
}
