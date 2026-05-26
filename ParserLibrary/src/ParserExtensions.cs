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
            // Try `first`; on MatchFailure fall through to `second`.
            // Success and hard failure short-circuit.
            var firstResult = first.ParseRaw(tokens);
            return firstResult.Match<ParseResult<T>>(
                onSuccess: (value, remaining) => new ParseSuccess<T>((T)value, remaining),
                onFailure: (error) => new ParseFailure<T>(error),
                onMatchFailure: () =>
                    second
                        .ParseRaw(tokens)
                        .Match<ParseResult<T>>(
                            onSuccess: (value, remaining) =>
                                new ParseSuccess<T>((T)value, remaining),
                            onFailure: (error) => new ParseFailure<T>(error),
                            onMatchFailure: () => new MatchFailure<T>()
                        )
            );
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
    public static int Run(this Parser<Func<int>> parser, ParseResult<Func<int>> result)
    {
        return result.Match(
            onSuccess: (callback, _) => callback(),
            onFailure: HandleParseFailure,
            onMatchFailure: () =>
            {
                if (parser._helpWasRequested)
                {
                    Parser.PrintHelp(parser);
                    return 0;
                }
                return HandleMatchFailure();
            }
        );
    }

    private static int HandleParseFailure(Error error)
    {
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

    public static Parser<DateTime> DateTimeOption(
        string name,
        string shortAlias,
        string description)
    {
        // just a string parser
        var stringOptionParser = new Parser.Option<string>(name, shortAlias, description)
            .Build();

        // and map the string to DateTime
        return Parser.Map<DateTime>(
            (string dateStr) =>
            {
                return DateTime.Parse(dateStr);
            },
            stringOptionParser
        );
    }
}
