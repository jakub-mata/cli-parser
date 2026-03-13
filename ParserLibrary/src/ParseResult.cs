namespace ParserLibrary;

using Errors = List<Error>;
public abstract record ParseResult<T>;

public record ParseSuccess<T>(T Value, string[] RemainingArgs) : ParseResult<T>;


public record ParseFailure<FuncT>(Errors Errors, bool IsMatchFailure = false) : ParseResult<FuncT>;