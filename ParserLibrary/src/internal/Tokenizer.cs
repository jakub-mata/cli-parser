using System.Collections.Generic;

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
        List<Token> tokens = [];
        foreach (string arg in args)
        {
            foreach (ITokenRule rule in rules)
            {
                if (rule.TryTokenize(arg, context, out IEnumerable<Token> nextTokens))
                {
                    foreach (Token token in nextTokens)
                    {
                        tokens.Add(token);
                    }
                    break;
                }
            }
        }
        return tokens;
    }

    private readonly TokenizerContext context = new();
}

internal class CLTokenizerFactory : TokenizerFactory
{
    public override ITokenizer GetTokenizer(string[] args)
    {
        return new CLTokenizer(args, [
            // Terminator Rules
            new TerminatorRule(),
            new TerminatedValueRule(),
            // Special option format rules
            new LongOptionWithEqualSignRule(),
            new ShortOptionWithEqualSignRule(),
            // Regular option rules
            new LongOptionRegularRule(),
            new ShortOptionRegularRule(),
            // Everything else is a value
            new FallbackRule()
        ]);
    }
}
