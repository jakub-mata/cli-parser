namespace ParserLibrary;

public static class ParserExtensions
{
    /// <summary>
    /// Represents a discriminated union of two commands.
    /// </summary>
    /// <typeparam name="T">The type of the callback as per SubCommand. Need not be specified.</typeparam>
    /// <param name="first">The first command parser.</param>
    /// <param name="second">The second command parser.</param>
    /// <returns></returns>
    public static Parser<T> Or<T>(this Parser<T> first, Parser<T> second)
    {
        return null;
    }
}