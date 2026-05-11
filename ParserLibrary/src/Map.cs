namespace ParserLibrary;

using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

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
        params SelfDescripting[] parsers
    )
    {
        ThrowIfConflict(parsers);

        Func<IReadOnlyList<Internal.Token>, ParseResult<TResult>> func = (tokens) =>
        {
            var parsedValues = new object[parsers.Length];
            var currentTokens = tokens;
            var executionOrder = sortStrategy.Sort(parsers).ToList();

            // TODO: I'm not really sure how to easily invert this so the business logic
            // is not inside the loop. Pls help.
            foreach (var indexed in executionOrder)
            {
                var earlyExit = indexed
                    .Parser.ParseRaw(currentTokens)
                    .Match<ParseResult<TResult>?>(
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
        object[] parsedValues
    )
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

    /// <summary>
    /// ThrowIfConflict makes sure there are not mutual conflict between
    /// parsers. It currently checks for conflicting names and aliases.
    /// </summary>
    /// <param name="parsers"></param>
    private static void ThrowIfConflict(SelfDescripting[] parsers)
    {
        ThrowIfConflictOnAlias(parsers);
    }

    private static void ThrowIfConflictOnAlias(SelfDescripting[] parsers)
    {
        HashSet<string> aliases = new();
        var conflictingParsers = parsers.Where(parser =>
        {
            bool conflictFound = IsAliasAlreadyDefined(
                parser.Metadata.SelectMany(m => m.Aliases),
                aliases
            );
            aliases.UnionWith(parser.Metadata.SelectMany(m => m.Aliases));
            return conflictFound;
        });

        if (conflictingParsers.Any())
        {
            var conflictParserNames = conflictingParsers.Select(p => p.Metadata[0].Name);
            throw new DuplicateNameException(
                "The following parsers have conflicting aliases: "
                    + string.Join(", ", conflictParserNames)
            );
        }
    }

    private static bool IsAliasAlreadyDefined(
        IEnumerable<string> nextAliases,
        IEnumerable<string> prevAliases
    ) => prevAliases.Intersect(nextAliases).Any();
}
