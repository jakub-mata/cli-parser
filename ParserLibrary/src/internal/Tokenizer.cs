using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace ParserLibrary.Internal;

/// <summary>
/// CLTokenizer is the main tokenizer for the command line. It satisfies the
/// ITokenizer interface.
/// </summary>
/// <param name="args">Arguments as received from Main</param>
/// <param name="rules">ITokenRule rules</param>
public class CLTokenizer(string[] args, IReadOnlyList<ITokenRule> rules) : ITokenizer
{
    public IReadOnlyList<Token> Tokenize()
    {
        return args.AsEnumerable()
            .Aggregate(
                new List<Token>(),
                (tokens, arg) => tokens.Concat(TokenizeArg(arg)).ToList()
            );
    }

    private IReadOnlyList<Token> TokenizeArg(string arg)
    {
        var matchedRule = rules.First(r => r.TryTokenize(arg, context, out IEnumerable<Token> _));
        _ = matchedRule.TryTokenize(arg, context, out IEnumerable<Token> tokens);
        return [.. tokens];
    }

    private readonly TokenizerContext context = new();
}

internal class CLTokenizerFactory : TokenizerFactory
{
    public override ITokenizer GetTokenizer(string[] args)
    {
        return new CLTokenizer(
            args,
            [
                // Terminator Rules
                new TerminatorRule(),
                new TerminatedValueRule(),
                // Help rule
                new HelpRule(),
                // Special option format rules
                new LongOptionWithEqualSignRule(),
                new ShortOptionWithEqualSignRule(),
                // Regular option rules
                new LongOptionRegularRule(),
                new ShortOptionRegularRule(),
                // Everything else is a value
                new FallbackRule(),
            ]
        );
    }
}
