namespace ParserLibrary;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ParserLibrary.Internal;
using RemainingParams = System.Collections.Generic.IReadOnlyList<Internal.Token>;

public interface SelfDescripting
{
    // A list of all metadata for --help
    IReadOnlyList<ArgumentMetadata> Metadata { get; }

    // Reflection bridge
    public ParseResult<object> ParseRaw(RemainingParams args);
}

public sealed class Parser<T> : SelfDescripting
{
    // The execution pipeline
    private Func<RemainingParams, ParseResult<T>> ParseFunction { get; }

    public IReadOnlyList<ArgumentMetadata> Metadata { get; }

    internal bool _helpWasRequested { get; private set; }

    internal Parser(
        Func<RemainingParams, ParseResult<T>> parseFunction,
        IReadOnlyList<ArgumentMetadata> metadata
    )
    {
        ParseFunction = parseFunction;
        Metadata = metadata;
    }

    /// <summary>
    /// Executes the parser on given arguments.
    /// </summary>
    /// <param name="args">Arguments as-received from Main</param>
    /// <returns>A ParseResult containing the callback to execute upon success
    /// or a list of errors upon failure.</returns>
    public ParseResult<T> Parse(string[] args) => Parse(args, new CLTokenizerFactory());

    public ParseResult<T> Parse(string[] args, TokenizerFactory tokenizerFactory)
    {
        RemainingParams tokens = tokenizerFactory.GetTokenizer(args).Tokenize();
        if (IsHelpRequested(tokens))
        {
            Parser.PrintHelp(this);
            _helpWasRequested = true;
            return new MatchFailure<T>();
        }
        return ParseFunction(tokens);
    }

    public ParseResult<object> ParseRaw(RemainingParams args) => ParseFunction(args).Objectify();

    private bool IsHelpRequested(RemainingParams tokens) => tokens.Any(t => t is HelpToken);
}

public static partial class Parser
{
    /// <summary>
    /// Assigns a given inner parser to a specific command.
    /// </summary>
    /// <typeparam name="TGlobal">Type of global settings which are applied here.</typeparam>
    /// <typeparam name="TSpecific">Type of the settings of the inner parser</typeparam>
    /// <param name="name">Name of the command</param>
    /// <param name="innerParser">The inner parser</param>
    /// <param name="callback">The callback to be run after the parser completes.</param>
    /// <param name="description">A help description.</param>
    /// <returns>A command parser.</returns>
    public static Parser<Func<TGlobal, int>> SubCommand<TGlobal, TSpecific>(
        string name,
        Parser<TSpecific> innerParser,
        Func<TGlobal, TSpecific, int> callback,
        string description
    )
    {
        ParseResult<Func<TGlobal, int>> func(RemainingParams tokens)
        {
            if (!DoesStartWithCommandName(tokens, name))
            {
                return new MatchFailure<Func<TGlobal, int>>();
            }

            var remaining = tokens.Skip(1).ToList();
            var result = innerParser.ParseRaw(remaining);
            return result.Match<ParseResult<Func<TGlobal, int>>>(
                onSuccess: (value, remaining) =>
                    new ParseSuccess<Func<TGlobal, int>>(
                        global => callback(global, (TSpecific)value),
                        remaining
                    ),
                onFailure: (Error error) => new ParseFailure<Func<TGlobal, int>>(error),
                onMatchFailure: () =>
                    new ParseFailure<Func<TGlobal, int>>(
                        new MissingRequired($"Invalid arguments for subcommand '{name}'")
                    )
            );
        }
        return new Parser<Func<TGlobal, int>>(func, innerParser.Metadata);
    }

    /// <summary>
    /// Assigns a given inner parser to a specific command.
    /// </summary>
    /// <typeparam name="TSpecific">Type of the settings of the inner parser</typeparam>
    /// <param name="name">Name of the command</param>
    /// <param name="innerParser">The inner parser</param>
    /// <param name="callback">The callback to be run after the parser completes.</param>
    /// <param name="description">A help description.</param>
    /// <returns>A command parser.</returns>
    public static Parser<Func<int>> SubCommand<TSpecific>(
        string name,
        Parser<TSpecific> innerParser,
        Func<TSpecific, int> callback,
        string description
    )
    {
        ParseResult<Func<int>> func(RemainingParams tokens)
        {
            if (!DoesStartWithCommandName(tokens, name))
            {
                return new MatchFailure<Func<int>>();
            }

            var remainingTokens = tokens.Skip(1).ToList();
            var result = innerParser.ParseRaw(remainingTokens);

            return result.Match<ParseResult<Func<int>>>(
                onSuccess: (value, remaining) =>
                    new ParseSuccess<Func<int>>(() => callback((TSpecific)value), remaining),
                onFailure: (Error error) => new ParseFailure<Func<int>>(error),
                onMatchFailure: () =>
                    new ParseFailure<Func<int>>(
                        new MissingRequired($"Invalid arguments for subcommand '{name}'")
                    )
            );
        }

        return new Parser<Func<int>>(func, innerParser.Metadata);
    }

    /// <summary>
    /// Allows to add global arguments which can be used anywhere. For example,
    /// `--verbose` can be specified so it needn't be defined in all commands.
    /// </summary>
    /// <typeparam name="TGlobal">Type identifying the global parser</typeparam>
    /// <param name="commandRouter">The encompassed parser.</param>
    /// <param name="globalParser">The global parser.</param>
    /// <returns>A parser for global commands.</returns>
    public static Parser<Func<int>> WithGlobals<TGlobal>(
        this Parser<Func<TGlobal, int>> commandRouter,
        Parser<TGlobal> globalParser
    )
    {
        ParseResult<Func<int>> func(RemainingParams tokens)
        {
            var globalResult = globalParser.ParseRaw(tokens);
            if (globalResult is ParseFailure<object> gf)
            {
                return new ParseFailure<Func<int>>(gf.Error);
            }
            if (globalResult is MatchFailure<object>)
            {
                return new MatchFailure<Func<int>>();
            }

            var globalSuccess =
                globalResult as ParseSuccess<object> ?? throw new NotImplementedException();
            var routerResult = commandRouter.ParseRaw(globalSuccess.RemainingArgs);
            return routerResult.Match<ParseResult<Func<int>>>(
                onSuccess: (value, remaining) =>
                    new ParseSuccess<Func<int>>(
                        () => ((Func<TGlobal, int>)value)((TGlobal)globalSuccess.Value),
                        remaining
                    ),
                onFailure: (error) => new ParseFailure<Func<int>>(error),
                onMatchFailure: () => new MatchFailure<Func<int>>()
            );
        }

        var combinedMeta = globalParser.Metadata.Concat(commandRouter.Metadata).ToList();
        return new Parser<Func<int>>(func, combinedMeta);
    }

    /// <summary>
    /// Prints automatically generated help information.
    /// </summary>
    /// <typeparam name="T">The type of settings of the parser</typeparam>
    /// <param name="parser">The parser who's information is to be displayed.</param>
    public static void PrintHelp<T>(Parser<T> parser)
    {
        Console.WriteLine($"Usage: [options] [arguments]");
        Console.WriteLine();

        var options = parser.Metadata.Where(m => m.Name.StartsWith("-")).ToList();
        var args = parser.Metadata.Where(m => !m.Name.StartsWith("-")).ToList();

        int maxNameLength =
            parser.Metadata.Count > 0
                ? parser.Metadata.Max(m => m.Name.Length) + HelpTextIndent
                : 0;
        DisplayArgs(args, maxNameLength);
        Console.WriteLine();
        DisplayOptions(options, maxNameLength);
    }

    private static void DisplayOptions(List<ArgumentMetadata> options, int maxNameLength)
    {
        if (options.Count == 0)
        {
            return;
        }

        Console.WriteLine("Options:");
        options.ForEach(option => PrintRow(option, maxNameLength));
        Console.WriteLine(
            $"{"-h, --help".PadRight(maxNameLength)} Show help and usage information"
        );
    }

    private static void DisplayArgs(List<ArgumentMetadata> args, int maxNameLength)
    {
        if (args.Count == 0)
        {
            return;
        }
        Console.WriteLine("Arguments:");
        args.ForEach(arg => PrintRow(arg, maxNameLength));
    }

    private static void PrintRow(ArgumentMetadata meta, int padding)
    {
        var requiredText = meta.IsRequired ? "(Required)" : "";
        var defaultText = meta.DefaultValue != null ? $"[Default: {meta.DefaultValue}]" : "";

        var fullDescription = $"{meta.Description} {requiredText} {defaultText}".Trim();
        Console.WriteLine($"{meta.Name.PadRight(padding)} {fullDescription}");
    }

    private static bool DoesStartWithCommandName(RemainingParams tokens, string name) =>
        tokens.Count > 0 && tokens[0] is ValueToken cmd && cmd.Value == name;

    private static readonly int HelpTextIndent = 4;
};

public interface ITokenizer
{
    public IReadOnlyList<Token> Tokenize();
}
