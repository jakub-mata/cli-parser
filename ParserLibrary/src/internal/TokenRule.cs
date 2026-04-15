using System.Collections.Generic;

namespace ParserLibrary.Internal;

public abstract record Token(string RawValue);

public record OptionToken(string Name) : Token(Name);
public record ValueToken(string Value) : Token(Value);

internal static class TokenIdentifier
{
    public static bool IsTerminator(string arg) => arg == "--";
    public static bool IsLongOption(string arg) => arg.StartsWith("--") && !IsTerminator(arg);

    public static bool IsShortOption(string arg) => arg.StartsWith('-') && !IsTerminator(arg) && !IsLongOption(arg);
}


public class TokenizerContext
{
    public bool IsTerminated { get; set; } = false;
}

public interface ITokenRule
{
    bool TryTokenize(string arg, TokenizerContext context, out IEnumerable<Token> tokens);
    protected static bool IsTerminator(string arg) => arg == "--";
}

public class TerminatedValueRule : ITokenRule
{
    public bool TryTokenize(string arg, TokenizerContext context, out IEnumerable<Token> tokens)
    {
        if (context.IsTerminated)
        {
            tokens = [new ValueToken(arg)];
            return true; 
        }
        tokens = [];
        return false; 
    }
}

public class TerminatorRule : ITokenRule
{
    public bool TryTokenize(string arg, TokenizerContext context, out IEnumerable<Token> tokens)
    {
        if (TokenIdentifier.IsTerminator(arg))
        {
            context.IsTerminated = true;
            tokens = [];
            return true;
        }
        tokens = [];
        return false;
    }
}

public class LongOptionRule : ITokenRule
{
    public bool TryTokenize(string arg, TokenizerContext context, out IEnumerable<Token> tokens)
    {
        if (TokenIdentifier.IsLongOption(arg))
        {
            var equalsIndex = arg.IndexOf('=');
            tokens = equalsIndex > 0
                ? [new OptionToken(arg[0..equalsIndex]), new ValueToken(arg[(equalsIndex + 1)..])]
                : [new OptionToken(arg)];
            return true;
        }
        tokens = [];
        return false;
    }
}

public class ShortOptionRule : ITokenRule
{
    public bool TryTokenize(string arg, TokenizerContext context, out IEnumerable<Token> tokens)
    {
        if (TokenIdentifier.IsShortOption(arg))
        {
            var equalsIndex = arg.IndexOf('=');
            tokens = equalsIndex > 0
                ? [new OptionToken(arg[0..equalsIndex]), new ValueToken(arg[(equalsIndex + 1)..])]
                : [new OptionToken(arg)];
            return true;
        }
        tokens = [];
        return false; 
    }
}

/// <summary>
/// FallbackRule is used when nothing else matches. Automatically considered a Value.
/// It must be the LAST rule to be used.
/// </summary>
public class FallbackRule : ITokenRule
{
    public bool TryTokenize(string arg, TokenizerContext context, out IEnumerable<Token> tokens)
    {
        tokens = [new ValueToken(arg)];
        return true;
    }
}

