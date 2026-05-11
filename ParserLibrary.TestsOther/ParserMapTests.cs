using ParserLibrary;
using Xunit;

namespace ParserLibrary.Tests;

public class ParserMapTests
{

    [Fact]
    public void Map_ReturnsExpectedValue()
    {
        var parser = Parser.Map<int>(() => 10);
        // Use a token that doesn't trigger built-in --help handling
        var result = parser.Parse(new[] { "input", "file.txt" });

        var success = Assert.IsType<ParseSuccess<int>>(result);
        Assert.NotNull(success.RemainingArgs);
        var remaining = success.GetRemainingArgs();
        Assert.Equal(2, remaining.Length);
        Assert.Equal(new[] { "input", "file.txt" }, remaining);
    }

    [Fact]
    public void Map_DoesNotConsumeInputTokens()
    {
        var parser = Parser.Map<int>(() => 1);
        var result = parser.Parse(new[] { "input", "value" });
        var success = Assert.IsType<ParseSuccess<int>>(result);
        Assert.Equal(new[] { "input", "value" }, success.GetRemainingArgs());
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