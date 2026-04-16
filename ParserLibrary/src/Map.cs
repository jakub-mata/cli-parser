namespace ParserLibrary;

using System;
using System.Collections.Generic;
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
    )
    {
        Func<IReadOnlyList<Internal.Token>, ParseResult<TResult>> func = (tokens) =>
        {
            var parsedValues = new object[parsers.Length];
            var currentTokens = tokens;
            for (int i = 0; i < parsers.Length; i++)
            {
                var result = parsers[i].ParseRaw(currentTokens);
                switch (result)
                {
                    case ParseFailure<object> failure:
                        return new ParseFailure<TResult>(failure.Error);
                    case MatchFailure<object> _:
                        parsedValues[i] = null;
                        break;
                    case ParseSuccess<object> success:
                        parsedValues[i] = success.Value;
                        currentTokens = success.RemainingArgs;
                        break;
                    default:
                        throw new Exception($"Unknown return type: {result}");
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