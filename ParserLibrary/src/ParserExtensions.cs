using System;
using System.Collections.Generic;
using System.Linq;

namespace ParserLibrary;

public static class ParserExtensions
{
    /// <summary>
    /// Represents a discriminated union of two commands.
    /// </summary>
    /// <typeparam name="T">The type of the callback as per SubCommand. Need not be specified.</typeparam>
    /// <param name="first">The first command parser.</param>
    /// <param name="second">The second command parser.</param>
    /// <returns></returns>
    public static Parser<T> Or<T>(this Parser<T> first, Parser<T> second)
    {
        Func<IReadOnlyList<Internal.Token>, ParseResult<T>> func = (tokens) =>
        {
            var firstResult = first.ParseRaw(tokens);
            if (firstResult is ParseSuccess<T> success)
            {
                return new ParseSuccess<T>(success.Value, success.RemainingArgs);
            }
            if (firstResult is ParseFailure<T> failure)
            {
                return new ParseFailure<T>(failure.Error);
            }

            // MatchFailure
            var secondResult = second.ParseRaw(tokens);
            return secondResult switch
            {
                ParseSuccess<object> s => new ParseSuccess<T>((T)s.Value, s.RemainingArgs),
                ParseFailure<object> f => new ParseFailure<T>(f.Error),
                MatchFailure<object> _ => new MatchFailure<T>(),
                _ => throw new Exception($"Unknown return type: {secondResult}")
            };

        };

        var combinedMeta = first.Metadata.Concat(second.Metadata).ToList();
        return new Parser<T>(func, combinedMeta);
    }


    /// <summary>
    /// Runs the callback function returned from Parse upon success, displays --help
    /// and prints errors upon failure.
    /// </summary>
    /// <param name="result">The result returned from .Parse()</param>
    /// <returns>An exit code.</returns>
    public static int Run(this Parser<Func<int>> _, ParseResult<Func<int>> result)
    {
        return result.Match(
             onSuccess: (callback, _) => callback(),
             onFailure: HandleParseFailure,
             onMatchFailure: HandleMatchFailure
        );
    }
    private static int HandleParseFailure(Error error) {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("Error: " + error.Message);
        if (!string.IsNullOrEmpty(error.Description))
        {
            Console.WriteLine(error.Description);
        }
        Console.ResetColor();
        Console.WriteLine("\nTry '--help' for more information.");
        return 1;
    }

    private static int HandleMatchFailure()
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("Error: Invalid or unknown command/arguments.");
        Console.ResetColor();
        Console.WriteLine("\nTry '--help' for more information.");
        return 1;
    }
}