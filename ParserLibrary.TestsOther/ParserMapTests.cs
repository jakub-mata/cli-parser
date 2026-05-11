using ParserLibrary;
using Xunit;

namespace ParserLibrary.Tests;

public class ParserMapTests
{

    [Fact]
    public void Map_ReturnsExpectedValue()
    {
        var parser = Parser.Map<int>(() => 10);
        var result = parser.Parse(new[] { "--help", "file.txt" });

        var success = Assert.IsType<ParseSuccess<int>>(result);
        Assert.NotNull(success.RemainingArgs);
        Assert.Equal(2, success.RemainingArgs.Length);
        Assert.Equal(new[] { "--help", "file.txt" }, success.RemainingArgs);
    }

    [Fact]
    public void Map_DoesNotConsumeInputTokens()
    {
        var parser = Parser.Map<int>(() => 1);
        var result = parser.Parse(new[] { "--help", "value" });
        var success = Assert.IsType<ParseSuccess<int>>(result);
        Assert.Equal(new[] { "--help", "value" }, success.RemainingArgs);
    }

    [Fact]
    public void Map_CallsFactoryFunctionOnlyOnParse()
    {
        int callCount = 0;
        var parser = Parser.Map<int>(() => 
        { 
            callCount++;
            return 1;
        });

        parser.Parse(new[] { "input" });

        Assert.Equal(1, callCount);
    }

    [Fact]
    public void Map_CallsFactoryOnlyOncePerParseCall()
    {
        int callCount = 0;

        var parser = Parser.Map<int>(() =>
        {
            callCount++;
            return 123;
        });

        parser.Parse(new[] { "a" });
        parser.Parse(new[] { "b" });

        Assert.Equal(2, callCount);
    }
}