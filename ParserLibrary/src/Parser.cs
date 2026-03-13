namespace ParserLibrary;

using System.Data;
using RemainingParams = string[];

public interface IParser
{
   // A list of all metadata for --help
   IReadOnlyList<ArgumentMetadata> Metadata { get; }
   // Reflection bridge
   ParseResult<object> ParseRaw(string[] args);
}

public sealed class Parser<T> : IParser
{
   // The execution pipeline
   private Func<RemainingParams, ParseResult<T>> ParseFunction { get; }

   public IReadOnlyList<ArgumentMetadata> Metadata { get; }

   public Parser(Func<string[], ParseResult<T>> parseFunction, IReadOnlyList<ArgumentMetadata> metadata)
   {
      ParseFunction = parseFunction;
      Metadata = metadata;
   }

   // Convenience method to execute the parser
   public ParseResult<T> Parse(string[] args) => ParseFunction(args);
   public int Run(ParseResult<T> result) { return 0; }
   public int ParseAndRun(string[] args)
   {
      return Run(Parse(args));
   }

   public ParseResult<object> ParseRaw(string[] args)
   {
      throw new NotImplementedException();
   }
}

public static partial class Parser
{
   private static string _delimeter = "--";
   private static readonly Predicate<string> isDelimeterValid = del =>
   {
      // TODO: Validate
      return true;
   };
   public static string Delimeter {
      get => _delimeter;
      set {
         if (!isDelimeterValid(value)) throw new InvalidExpressionException("invalid delimeter");
         _delimeter = value;
      }
   }
   public static Parser<Func<TGlobal, int>> SubCommand<TGlobal, TSpecific>(
      string name,
      Parser<TSpecific> innerParser,
      Func<TGlobal, TSpecific, int> callback,
      string description
   )
   {
      throw new NotImplementedException();
   }

   public static Parser<Func<int>> SubCommand<TSpecific>(
      string name,
      Parser<TSpecific> innerParser,
      Func<TSpecific, int> callback,
      string description
   )
   {
      throw new NotImplementedException();
   }

   /// <summary>
   /// Allows to add global arguments which can be used anywhere. For example,
   /// `--verbose` can be specified so it needn't be defined in all commands.
   /// </summary>
   /// <typeparam name="TGlobal">Type identifying the global parser</typeparam>
   /// <param name="commandRouter">The encompassed parser.</param>
   /// <param name="globalParser">The global parser.</param>
   /// <returns></returns>
   public static Parser<Func<int>> WithGlobals<TGlobal>(
      this Parser<Func<TGlobal, int>> commandRouter,
      Parser<TGlobal> globalParser
   )
   {
      throw new NotImplementedException();
   }
   
   public static void PrintHelp<T>(Parser<T> parser)
   {
   }
};
