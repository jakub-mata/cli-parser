using ParserLibrary;
using Xunit;

namespace ParserLibrary.Tests;

public class OptionConstructorTests
{
    [Theory]
    [InlineData("config")]
    [InlineData("cfg")]
    [InlineData("c")]
    public void Option_BuildsParser_And_ParsesArguments(string name)
    {
        var opt = new Parser.Option<string>(name, "desc");
        var parser = opt.Build();
        var result = parser.Parse(new[] { $"--{name}", "value" });
        var success = Assert.IsType<ParseSuccess<string>>(result);

        Assert.Equal($"--{name}", success.RemainingArgs[0]);
        Assert.Equal("value", success.RemainingArgs[1]);
    }

    [Fact]
    public void Option_Build_ReturnsValidParserInstance()
    {
        var opt = new Parser.Option<string>("config", "desc");
        var parser = opt.Build();

        Assert.IsType<Parser<string>>(parser);
    }
}