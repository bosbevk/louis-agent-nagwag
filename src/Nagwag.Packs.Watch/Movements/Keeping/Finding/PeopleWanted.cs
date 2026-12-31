namespace Nagwag.Packs.Watch.Movements.Keeping.Finding;

/// <summary>Whether the events that are looked for have people in them.</summary>
public enum PeopleWanted
{
    /// <summary>Either will do.</summary>
    Any,

    /// <summary>Somebody was seen.</summary>
    With,

    /// <summary>Photos were read, and nobody was seen on those.</summary>
    Without
}
