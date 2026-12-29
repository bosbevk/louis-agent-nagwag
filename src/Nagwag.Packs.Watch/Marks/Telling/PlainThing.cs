using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Marks.Telling;

/// <summary>
/// The things that a photo calls by their name. Anything else stands there by its kind, and what the reader called it
/// is told in words. No weapon is here: a reader takes many a thing for one, and a photo would say it
/// as if it were sure.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
internal enum PlainThing
{
    /// <summary>A dog.</summary>
    [WireName("dog")] Dog,

    /// <summary>A cat.</summary>
    [WireName("cat")] Cat,

    /// <summary>A bird.</summary>
    [WireName("bird")] Bird,

    /// <summary>A chicken.</summary>
    [WireName("chicken")] Chicken,

    /// <summary>A horse.</summary>
    [WireName("horse")] Horse,

    /// <summary>A cow.</summary>
    [WireName("cow")] Cow,

    /// <summary>A sheep.</summary>
    [WireName("sheep")] Sheep,

    /// <summary>A goat.</summary>
    [WireName("goat")] Goat,

    /// <summary>A pig.</summary>
    [WireName("pig")] Pig,

    /// <summary>A rabbit.</summary>
    [WireName("rabbit")] Rabbit,

    /// <summary>A monkey.</summary>
    [WireName("monkey")] Monkey,

    /// <summary>A snake.</summary>
    [WireName("snake")] Snake,

    /// <summary>A car.</summary>
    [WireName("car")] Car,

    /// <summary>A van.</summary>
    [WireName("van")] Van,

    /// <summary>A truck.</summary>
    [WireName("truck")] Truck,

    /// <summary>A pickup.</summary>
    [WireName("pickup")] Pickup,

    /// <summary>A tractor.</summary>
    [WireName("tractor")] Tractor,

    /// <summary>A trailer.</summary>
    [WireName("trailer")] Trailer,

    /// <summary>A motorbike.</summary>
    [WireName("motorbike")] Motorbike,

    /// <summary>A bicycle.</summary>
    [WireName("bicycle")] Bicycle,

    /// <summary>A bag.</summary>
    [WireName("bag")] Bag,

    /// <summary>A backpack.</summary>
    [WireName("backpack")] Backpack,

    /// <summary>A suitcase.</summary>
    [WireName("suitcase")] Suitcase,

    /// <summary>A basket.</summary>
    [WireName("basket")] Basket,

    /// <summary>A box.</summary>
    [WireName("box")] Box,

    /// <summary>A parcel.</summary>
    [WireName("parcel")] Parcel,

    /// <summary>A bottle.</summary>
    [WireName("bottle")] Bottle,

    /// <summary>A cup.</summary>
    [WireName("cup")] Cup,

    /// <summary>A plate.</summary>
    [WireName("plate")] Plate,

    /// <summary>A bucket.</summary>
    [WireName("bucket")] Bucket,

    /// <summary>A phone.</summary>
    [WireName("phone")] Phone,

    /// <summary>A laptop.</summary>
    [WireName("laptop")] Laptop,

    /// <summary>A book.</summary>
    [WireName("book")] Book,

    /// <summary>A torch.</summary>
    [WireName("torch")] Torch,

    /// <summary>An umbrella.</summary>
    [WireName("umbrella")] Umbrella,

    /// <summary>A ladder.</summary>
    [WireName("ladder")] Ladder,

    /// <summary>A broom.</summary>
    [WireName("broom")] Broom,

    /// <summary>A chair.</summary>
    [WireName("chair")] Chair,

    /// <summary>A blanket.</summary>
    [WireName("blanket")] Blanket,

    /// <summary>A hat.</summary>
    [WireName("hat")] Hat,

    /// <summary>A ball.</summary>
    [WireName("ball")] Ball,

    /// <summary>A toy.</summary>
    [WireName("toy")] Toy
}
