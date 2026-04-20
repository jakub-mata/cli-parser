using System;
using ParserLibrary;
using Xunit;

namespace ParserLibrary.Tests;

public class OptionValidationTests
{
    [Theory]
    [InlineData("config")]
    [InlineData("cfg")]
    [InlineData("c")]
    public void Option_ValidNames_DoesNotThrow(string name)
    {
        var opt = new Parser.Option<string>(name, "desc");
        var parser = opt.Build();
        var mapped = Parser.Map<int>(() => 3, parser);
        var parsed = mapped.Parse(new[] { $"--{name}", "value" });
        var success = Assert.IsType<ParseSuccess<int>>(parsed);

        Assert.Equal(3, success.Value);
        Assert.Contains($"--{name}", success.RemainingArgs);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Option_InvalidNames_ThrowsArgumentException(string name)
    {
        var ex = Assert.Throws<ArgumentException>(() => new Parser.Option<string>(name, "desc"));
        Assert.Contains("name", ex.Message, StringComparison.OrdinalIgnoreCase);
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

        Assert.IsType<ParseSuccess<string>>(optionalResult);
        Assert.IsType<ParseFailure<string>>(requiredResult);
    }

    [Theory]
    [InlineData("config")]
    public void Option_AcceptsAndParsesValue(string name)
    {
        var opt = new Parser.Option<string>(name, "desc").Build();

        var parser = Parser.Map<string>(() => "OK", opt);
        var result = parser.Parse(new[] { $"--{name}", "value" });

        var success = Assert.IsType<ParseSuccess<string>>(result);
        Assert.Equal("value", success.RemainingArgs[0]);
        Assert.Equal("OK", success.Value);
    }
}