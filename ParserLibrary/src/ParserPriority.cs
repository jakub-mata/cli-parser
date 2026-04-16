namespace ParserLibrary;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata.Ecma335;

public record struct IndexedParser(int OriginalIndex, SelfDescripting Parser);

public interface IParserSortStrategy
{
    IEnumerable<IndexedParser> Sort(SelfDescripting[] parsers);
}

public class PositionalLastStrategy : IParserSortStrategy
{
    public IEnumerable<IndexedParser> Sort(SelfDescripting[] parsers)
        => parsers
            .Select((parser, index) => new IndexedParser(index, parser))
            .OrderByDescending(ip => ip.Parser.Metadata.Any(m => { Console.WriteLine($"Name: {m.Name}"); return m.Name.StartsWith('-'); } )); 
}