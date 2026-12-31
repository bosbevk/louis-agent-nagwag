namespace Nagwag.Bench.Cli.Typing;

/// <summary>Which photo a typed word asks the program itself to open.</summary>
internal enum WhichPhoto
{
    /// <summary>The one offered last, while no line of the person's has gone to the AI since.</summary>
    Offered,

    /// <summary>The newest of the chat, also when it shows nobody and was never offered.</summary>
    Newest,

    /// <summary>The newest they were told of with somebody in it.</summary>
    OfSomebody
}
