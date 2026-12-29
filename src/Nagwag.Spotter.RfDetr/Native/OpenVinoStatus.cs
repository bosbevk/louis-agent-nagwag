namespace Nagwag.Spotter.RfDetr.Native;

/// <summary>How a call to Intel's C interface went, as its <c>ov_status_e</c>: 0 is good, a fault below.</summary>
internal enum OpenVinoStatus
{
    Ok = 0,
    GeneralError = -1,
    NotImplemented = -2,
    NetworkNotLoaded = -3,
    ParameterMismatch = -4,
    NotFound = -5,
    OutOfBounds = -6,
    Unexpected = -7,
    RequestBusy = -8,
    ResultNotReady = -9,
    NotAllocated = -10,
    InferNotStarted = -11,
    NetworkNotRead = -12,
    InferCancelled = -13,
    InvalidCParameter = -14,
    UnknownCError = -15,
    NotImplementedCMethod = -16,
    UnknownException = -17
}
