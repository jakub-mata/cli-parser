namespace ParserLibrary;

using Errors = List<Error>;
public abstract record ParseResult<T>;

/// <summary>
/// A class representing a successful parse.
/// </summary>
/// <typeparam name="T">Either the type of the settings (when returned from Map)
/// or of a callback function(when returned from SubCommand).</typeparam>
/// <param name="Value">Parsed settings or callback.</param>
/// <param name="RemainingArgs">Arguments remaining in the input.</param>
public record ParseSuccess<T>(T Value, string[] RemainingArgs) : ParseResult<T>;

/// <summary>
/// A class representing an erroneous parse due to ill-formed user input.
/// </summary>
/// <typeparam name="FuncT"></typeparam>
/// <param name="Errors">A list of errors found.</param>
/// <param name="IsMatchFailure">Whether the parser failed to match any input.</param>
public record ParseFailure<T>(Errors Errors, bool IsMatchFailure = false) : ParseResult<T>;