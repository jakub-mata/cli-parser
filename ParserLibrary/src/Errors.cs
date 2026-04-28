namespace ParserLibrary;

/// <summary>
/// Error is an abstract record representing all possible erroneous outcomes of parsing.
/// Specific errors inherit from this class.
/// </summary>
/// <param name="Message">The specific error description</param>
/// <param name="Description">The general description of the type of error</param>
public abstract record Error(string Message, string? Description);

/* Definitions of various errors */

public sealed record TypeCastError(string Msg) 
: Error(
    Msg,
    "The provided argument cannot be cast to the desired type."
);
public sealed record MissingRequired(string Msg)
: Error(
    Msg,
    "A required argument or parameter is missing."
);
public sealed record ValidationError(string Msg)
: Error(
    Msg,
    "The provided value was of the correct type, but did not pass validation."
);

// And so on...