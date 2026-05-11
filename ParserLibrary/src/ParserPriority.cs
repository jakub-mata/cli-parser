namespace ParserLibrary;

using System.Collections.Generic;
using System.Linq;

public record struct IndexedParser(int OriginalIndex, SelfDescripting Parser);

public interface IParserSortStrategy
{
    IEnumerable<IndexedParser> Sort(SelfDescripting[] parsers);
}

public class PositionalLastStrategy : IParserSortStrategy
{
    public IEnumerable<IndexedParser> Sort(SelfDescripting[] parsers) =>
        parsers
            .Select((parser, index) => new IndexedParser(index, parser))
            .OrderByDescending(ip => ip.Parser.Metadata.Any(m => m.Name.StartsWith('-')));
}
