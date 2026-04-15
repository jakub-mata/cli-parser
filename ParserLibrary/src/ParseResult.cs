using System.Collections.Generic;


namespace ParserLibrary;

public abstract record ParseResult<T>;

/// <summary>
/// A class representing a successful parse.
/// </summary>
/// <typeparam name="T">Either the type of the settings (when returned from Map)
/// or of a callback function(when returned from SubCommand).</typeparam>
/// <param name="Value">Parsed settings or callback.</param>
/// <param name="RemainingArgs">Arguments remaining in the input.</param>
public record ParseSuccess<T>(T Value, IReadOnlyList<Internal.Token?> RemainingArgs) : ParseResult<T>;

/// <summary>
/// A class representing an erroneous parse due to ill-formed user input.
/// </summary>
/// <typeparam name="T"></typeparam>
/// <param name="Error">The fatal error found.</param>
public record ParseFailure<T>(Error Error) : ParseResult<T>;

/// <summary>
/// A class representing a state when a parser fails to match user input to expected
/// values.
/// </summary>
/// <typeparam name="T"></typeparam>
public record MatchFailure<T>() : ParseResult<T>;