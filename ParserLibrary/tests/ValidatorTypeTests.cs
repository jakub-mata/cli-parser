using System;
using ParserLibrary;
using Xunit;

namespace ParserLibrary.Tests;

public class ValidatorTypeTests
{
    private const int MinAllowedValue = 0;
    private const int MaxAllowedValue = 10;

    [Theory]
    [InlineData("5")]
    [InlineData("0")]
    public void IntValidator_AllowsValidValues(string input)
    {
        var expected = int.Parse(input);
        var opt = new Parser.Option<int>("count", "desc").SetValidator(v => v >= MinAllowedValue && v <= MaxAllowedValue);
        var parser = Parser.Map<int>(() => expected, opt.Build());
        var result = parser.Parse(new[] { input });
        var success = Assert.IsType<ParseSuccess<int>>(result);

        Assert.Equal(expected, success.Value);
        Assert.NotNull(success.RemainingArgs);
        Assert.Equal(input, success.RemainingArgs[0]);
    }

    [Theory]
    [InlineData("-1")] 
    [InlineData("11")] 
    public void IntValidator_RejectsInvalidValues(string input)
    {
        var opt = new Parser.Option<int>("count", "desc").SetValidator(v => v >= MinAllowedValue && v <= MaxAllowedValue);
        var parser = Parser.Map<int>(() => int.Parse(input), opt.Build());
        var result = parser.Parse(new[] { input });
        var failure = Assert.IsType<ParseFailure<int>>(result);

        Assert.NotNull(failure.Error);
        Assert.IsType<ArgumentException>(failure.Error);
        Assert.Contains("count", failure.Error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("a")]
    [InlineData("b")]
    public void EnumValidator_AllowsValidValues(string value)
    {
        var domain = new[] { "a", "b" };
        var opt = new Parser.Option<string>("mode", "desc").SetValidator(v => Array.IndexOf(domain, v) >= 0);
        var parser = Parser.Map<string>(() => "mapped", opt.Build());
        var result = parser.Parse(new[] { value });
        var success = Assert.IsType<ParseSuccess<string>>(result);

        Assert.Equal("mapped", success.Value);
        Assert.Equal(value, success.RemainingArgs[0]);
    }

    [Fact]
    public void EnumValidator_RejectsInvalidValues()
    {
        var domain = new[] { "a", "b" };
        var opt = new Parser.Option<string>("mode", "desc").SetValidator(v => Array.IndexOf(domain, v) >= 0);
        var parser = Parser.Map<string>(() => "x", opt.Build());
        var result = parser.Parse(new[] { "c" });
        var failure = Assert.IsType<ParseFailure<string>>(result);

        Assert.NotNull(failure.Error);
        Assert.IsType<ArgumentException>(failure.Error);
        Assert.Contains("mode", failure.Error.Message, StringComparison.OrdinalIgnoreCase);
    }
}
