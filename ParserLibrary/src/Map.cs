namespace ParserLibrary;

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
        return new Parser<TResult>(
            (args)=>{ 
                Console.WriteLine("Parsing....");
                return new ParseSuccess<TResult>(default, null);
            }, 
            null
            );
    }
}