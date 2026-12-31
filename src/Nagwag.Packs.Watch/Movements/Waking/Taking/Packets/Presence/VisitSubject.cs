namespace Nagwag.Packs.Watch.Movements.Waking.Taking.Packets.Presence;

/// <summary>What the local observation can say about people in the frame.</summary>
internal enum VisitSubject
{
    /// <summary>It looked, and can't tell.</summary>
    Uncertain,

    /// <summary>It sees a person.</summary>
    Person,

    /// <summary>It sees an animal and no person.</summary>
    AnimalOnly,

    /// <summary>It sees nobody.</summary>
    Absent,

    /// <summary>It never looked at this still, being busy or too slow, so it says nothing of who is there.</summary>
    NotLooked
}
