namespace ParserLibrary.Internal;

public abstract class TokenizerFactory
{
    public abstract ITokenizer GetTokenizer(string[] args);
}
