namespace ParserLibrary;

using System;
using System.Collections.Generic;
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

   internal Parser(Func<RemainingParams, ParseResult<T>> parseFunction, IReadOnlyList<ArgumentMetadata> metadata)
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
   public ParseResult<T> Parse(string[] args) => ParseFunction(args);

   /// <summary>
   /// Runs the callback function returned from Parse upon success, displays --help
   /// and prints errors upon failure.
   /// </summary>
   /// <param name="result">The result returned from .Parse()</param>
   /// <returns>An exit code.</returns>
   public int Run(ParseResult<T> result) { return 0; }

   public ParseResult<object> ParseRaw(RemainingParams args)
   {
      return null;
   }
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
      return null;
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
      return null;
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
      return null;
   }
   
   /// <summary>
   /// Prints automatically generated help information.
   /// </summary>
   /// <typeparam name="T">The type of settings of the parser</typeparam>
   /// <param name="parser">The parser who's information is to be displayed.</param>
   public static void PrintHelp<T>(Parser<T> parser)
   {
   }
};

public interface ITokenizer
{
   public IReadOnlyList<Token?> Tokenize();
}
