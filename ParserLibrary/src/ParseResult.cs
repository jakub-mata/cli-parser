using System;
using System.Collections.Generic;
using System.Linq;
using ParserLibrary.Internal;

namespace ParserLibrary;

public abstract record ParseResult<T>
{
    internal abstract ParseResult<object> Objectify();

    internal abstract TOut Match<TOut>(
        Func<T, IReadOnlyList<Internal.Token>, TOut> onSuccess,
        Func<Error, TOut> onFailure,
        Func<TOut> onMatchFailure
    );
}

/// <summary>
/// A class representing a successful parse.
/// </summary>
/// <typeparam name="T">Either the type of the settings (when returned from Map)
/// or of a callback function(when returned from SubCommand).</typeparam>
/// <param name="Value">Parsed settings or callback.</param>
/// <param name="RemainingArgs">Arguments remaining in the input.</param>
public record ParseSuccess<T>(T Value, IReadOnlyList<Internal.Token> RemainingArgs) : ParseResult<T>
{
    internal override ParseResult<object> Objectify() =>
        new ParseSuccess<object>(Value!, RemainingArgs);

    internal override TOut Match<TOut>(
        Func<T, IReadOnlyList<Token>, TOut> onSuccess,
        Func<Error, TOut> onFailure,
        Func<TOut> onMatchFailure
    ) => onSuccess(Value, RemainingArgs);

    public string[] GetRemainingArgs() => [.. RemainingArgs.Select(t => t.RawValue)];
}

/// <summary>
/// A class representing an erroneous parse due to ill-formed user input.
/// </summary>
/// <typeparam name="T"></typeparam>
/// <param name="Error">The fatal error found.</param>
public record ParseFailure<T>(Error Error) : ParseResult<T>
{
    internal override ParseResult<object> Objectify() => new ParseFailure<object>(Error);

    internal override TOut Match<TOut>(
        Func<T, IReadOnlyList<Token>, TOut> onSuccess,
        Func<Error, TOut> onFailure,
        Func<TOut> onMatchFailure
    ) => onFailure(Error);
}

/// <summary>
/// A class representing a state when a parser fails to match user input to expected
/// values.
/// </summary>
/// <typeparam name="T"></typeparam>
public record MatchFailure<T>() : ParseResult<T>
{
    internal override ParseResult<object> Objectify() => new MatchFailure<object>();

    internal override TOut Match<TOut>(
        Func<T, IReadOnlyList<Token>, TOut> onSuccess,
        Func<Error, TOut> onFailure,
        Func<TOut> onMatchFailure
    ) => onMatchFailure();
}
