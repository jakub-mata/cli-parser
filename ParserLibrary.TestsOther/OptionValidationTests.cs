using System;
using ParserLibrary;
using Xunit;

namespace ParserLibrary.Tests;

public class OptionValidationTests
{
    [Theory]
    [InlineData("config")]
    [InlineData("cfg")]
    public void Option_ValidNames_DoesNotThrow(string name)
    {
        var opt = new Parser.Option<string>(name, "desc");
        var parser = opt.Build();
        var mapped = Parser.Map<int>((string _) => 3, parser);
        var parsed = mapped.Parse(new[] { $"--{name}", "value" });
        var success = Assert.IsType<ParseSuccess<int>>(parsed);

        Assert.Equal(3, success.Value);
        Assert.Empty(success.RemainingArgs);
    }

    [Theory]
    [InlineData("")]
    public void Option_InvalidNames_ThrowsArgumentException(string name)
    {
        var opt = new Parser.Option<string>(name, "desc");
        var ex = Assert.Throws<ArgumentException>(() => opt.Build());
        Assert.NotNull(ex.Message);
    }

    [Theory]
    [InlineData("count")]
    [InlineData("limit")]
    public void Option_Build_ReturnsParserInstance(string name)
    {
        var opt = new Parser.Option<int>(name, "desc");
        var parser = opt.Build();

        Assert.IsType<Parser<int>>(parser);
    }

    [Fact]
    public void Required_ChangesBehaviorComparedToNonRequired()
    {
        var optional = new Parser.Option<string>("config", "desc");
        var required = new Parser.Option<string>("config", "desc").Required();

        var optionalResult = optional.Build().Parse(Array.Empty<string>());
        var requiredResult = required.Build().Parse(Array.Empty<string>());

        // Optional + missing -> MatchFailure
        // Required + missing -> ParseFailure with MissingRequired
        Assert.IsType<MatchFailure<string>>(optionalResult);
        Assert.IsType<ParseFailure<string>>(requiredResult);
    }

    [Theory]
    [InlineData("config")]
    public void Option_AcceptsAndParsesValue(string name)
    {
        var opt = new Parser.Option<string>(name, "desc").Build();

        // Factory takes the parsed string value, here we ignore it and return OK
        var parser = Parser.Map<string>((string _) => "OK", opt);
        var result = parser.Parse(new[] { $"--{name}", "value" });

        var success = Assert.IsType<ParseSuccess<string>>(result);
        // Option consumes both tokens and factory result wins as Value
        Assert.Empty(success.RemainingArgs);
        Assert.Equal("OK", success.Value);
    }
}
