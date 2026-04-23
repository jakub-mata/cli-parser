namespace ParserLibrary;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

public static partial class Parser
{
    /// <summary>
    /// Maps a settings factory method to parsed values.
    /// </summary>
    /// <typeparam name="TResult">Type of the settings record.</typeparam>
    /// <param name="factory">A factory method for building settings.</param>
    /// <param name="parsers">Parsers for individual settings (Flag,Option,PositionalArgument).</param>
    /// <returns>A parser mapped to given settings.</returns>
    public static Parser<TResult> Map<TResult>(
        Delegate factory,
        params SelfDescripting[] parsers 
    ) => Map<TResult>(factory, new PositionalLastStrategy(), parsers);

    public static Parser<TResult> Map<TResult>(
        Delegate factory,
        IParserSortStrategy sortStrategy,
        params SelfDescripting[] parsers)
    {
        Func<IReadOnlyList<Internal.Token>, ParseResult<TResult>> func = (tokens) =>
        {
            var parsedValues = new object[parsers.Length];
            var currentTokens = tokens;
            var executionOrder = sortStrategy.Sort(parsers).ToList();

            // TODO: I'm not really sure how to easily invert this so the business logic
            // is not inside the loop. Pls help.
            foreach (var indexed in executionOrder)
            {
                var earlyExit = indexed.Parser.ParseRaw(currentTokens).Match<ParseResult<TResult>?>(
                    onSuccess: (value, rem) =>
                    {
                        parsedValues[indexed.OriginalIndex] = value;
                        currentTokens = rem;
                        return null;
                    },
                    onFailure: err => new ParseFailure<TResult>(err),
                    onMatchFailure: () =>
                    {
                        parsedValues[indexed.OriginalIndex] = null!;
                        return null;
                    }
                );
                if (earlyExit != null)
                {
                    return earlyExit;
                }
            }
            return FeedSettings<TResult>(factory, currentTokens, parsedValues);
        };
        var combinedMeta = parsers.SelectMany(p => p.Metadata).ToList();
        return new Parser<TResult>(func, combinedMeta);
    }

    private static ParseResult<TResult> FeedSettings<TResult>(
        Delegate factory,
        IReadOnlyList<Internal.Token> remainingTokens,
        object[] parsedValues)
    {
        try
        {
            var finalResult = (TResult)factory.DynamicInvoke(parsedValues)!;
            return new ParseSuccess<TResult>(finalResult, remainingTokens);
        }
        catch (Exception ex)
        {
            return new ParseFailure<TResult>(new TypeCastError(ex.Message));
        }
    }
}