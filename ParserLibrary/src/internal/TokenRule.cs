using System.Collections.Generic;

namespace ParserLibrary.Internal;

public abstract record Token(string RawValue);

public record OptionToken(string Name) : Token(Name);

public record ValueToken(string Value) : Token(Value);

public record ShortGroupToken(string Characters) : Token("-" + Characters);

public record HelpToken() : Token("--help");

internal static class TokenIdentifier
{
    public static bool IsTerminator(string arg) => arg == "--";

    public static bool IsLongOption(string arg) => arg.StartsWith("--") && !IsTerminator(arg);

    public static bool IsShortOption(string arg) =>
        arg.StartsWith('-') && !IsTerminator(arg) && !IsLongOption(arg);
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

/// <summary>
/// TerminatorRule must be places first
/// </summary>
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

public class HelpRule : ITokenRule
{
    public bool TryTokenize(string arg, TokenizerContext context, out IEnumerable<Token> tokens)
    {
        if (IsHelpRequested(arg))
        {
            tokens = [new HelpToken()];
            return true;
        }
        tokens = [];
        return false;
    }

    private static bool IsHelpRequested(string arg) => arg == "-h" || arg == "--help";
}

/// <summary>
/// LongOptionRegularRule describes long options in the
/// format of --filename
/// </summary>
public class LongOptionRegularRule : ITokenRule
{
    public bool TryTokenize(string arg, TokenizerContext context, out IEnumerable<Token> tokens)
    {
        if (!TokenIdentifier.IsLongOption(arg))
        {
            tokens = [];
            return false;
        }
        tokens = [new OptionToken(arg)];
        return true;
    }
}

/// <summary>
/// LongOptionWithEqualSignRule describes long options (except for flags!) in the
/// format of --filename=file.txt
/// </summary>
public class LongOptionWithEqualSignRule : ITokenRule
{
    public bool TryTokenize(string arg, TokenizerContext context, out IEnumerable<Token> tokens)
    {
        if (!IsLongOptionWithEqualSign(arg))
        {
            tokens = [];
            return false;
        }
        int equalSignIdx = arg.IndexOf('=');
        tokens = [new OptionToken(arg[0..equalSignIdx]), new ValueToken(arg[(equalSignIdx + 1)..])];
        return true;
    }

    private static bool IsLongOptionWithEqualSign(string arg) =>
        TokenIdentifier.IsLongOption(arg) && arg.IndexOf('=') >= minEqualSignIdx;

    private static readonly int minEqualSignIdx = 4;
}

/// <summary>
/// ShortOptionRegularRule describes short options in the
/// format of -v
/// </summary>
public class ShortOptionRegularRule : ITokenRule
{
    public bool TryTokenize(string arg, TokenizerContext context, out IEnumerable<Token> tokens)
    {
        if (!TokenIdentifier.IsShortOption(arg))
        {
            tokens = [];
            return false;
        }
        tokens = [new ShortGroupToken(arg[1..])];
        return true;
    }
}

/// <summary>
/// ShortOptionWithEqualSignRule describes short options (except for flags!) in the
/// format of -f=file.txt
/// </summary>
public class ShortOptionWithEqualSignRule : ITokenRule
{
    public bool TryTokenize(string arg, TokenizerContext context, out IEnumerable<Token> tokens)
    {
        if (!IsShortOptionWithEqualSign(arg))
        {
            tokens = [];
            return false;
        }
        tokens = [new OptionToken(arg[0..equalSignIdx]), new ValueToken(arg[(equalSignIdx + 1)..])];
        return true;
    }

    private static bool IsShortOptionWithEqualSign(string arg) =>
        TokenIdentifier.IsShortOption(arg) && arg.IndexOf('=') == equalSignIdx;

    private static readonly int equalSignIdx = 2;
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
