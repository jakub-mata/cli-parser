namespace ParserLibrary;

public static partial class Parser
{
    public static Parser<TResult> Map<TResult>(
        Delegate factory,
        params IParser[] parsers 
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