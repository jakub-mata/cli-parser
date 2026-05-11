using ParserLibrary;
using Xunit;

namespace ParserLibrary.Tests;

public class OptionConstructorTests
{
    [Theory]
    [InlineData("config")]
    [InlineData("cfg")]
    public void Option_BuildsParser_And_ParsesArguments(string name)
    {
        var opt = new Parser.Option<string>(name, "desc");
        var parser = opt.Build();
        var result = parser.Parse(new[] { $"--{name}", "value" });
        var success = Assert.IsType<ParseSuccess<string>>(result);

        // The Option<string> parser consumes both its long alias and its value,
        // exposing the parsed value via Value and leaving RemainingArgs empty.
        Assert.Equal("value", success.Value);
        Assert.Empty(success.RemainingArgs);
    }

    [Fact]
    public void Option_Build_ReturnsValidParserInstance()
    {
        var opt = new Parser.Option<string>("config", "desc");
        var parser = opt.Build();

        Assert.IsType<Parser<string>>(parser);
    }
}
