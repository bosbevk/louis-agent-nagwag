namespace Nagwag.Packs.Watch.Noticing;

/// <summary>What one ask of the Eye told about its motion sensor.</summary>
internal enum HeatAnswer
{
    /// <summary>
    /// No reading: nobody answered in time, the answer couldn't be read, or the sensor's half of it was empty.
    /// </summary>
    Nothing,

    /// <summary>The Eye answered, but lets nobody read its sensors in the state it is in.</summary>
    Refused,

    /// <summary>The sensor notices no movement now.</summary>
    Still,

    /// <summary>The sensor notices movement now.</summary>
    Movement
}
