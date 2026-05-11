using System;
using ParserLibrary;
using Xunit;

namespace ParserLibrary.Tests;

public class ValidatorTypeTests
{
    private const int MinAllowedValue = 0;
    private const int MaxAllowedValue = 10;

    private static ValidationError? RangeValidator(int v) =>
        v >= MinAllowedValue && v <= MaxAllowedValue
            ? null
            : new ValidationError($"count must be in [{MinAllowedValue}, {MaxAllowedValue}]");

    [Theory]
    [InlineData("5")]
    [InlineData("0")]
    public void IntValidator_AllowsValidValues(string input)
    {
        var expected = int.Parse(input);
        var opt = new Parser.Option<int>("count", "desc").SetValidator(RangeValidator);
        var parser = Parser.Map<int>((int v) => v, opt.Build());
        // Pass the value via the option so the validator actually runs
        var result = parser.Parse(new[] { "--count", input });
        var success = Assert.IsType<ParseSuccess<int>>(result);

        Assert.Equal(expected, success.Value);
        Assert.NotNull(success.RemainingArgs);
        Assert.Empty(success.RemainingArgs);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("11")]
    public void IntValidator_RejectsInvalidValues(string input)
    {
        var opt = new Parser.Option<int>("count", "desc").SetValidator(RangeValidator);
        var parser = Parser.Map<int>((int v) => v, opt.Build());
        var result = parser.Parse(new[] { "--count", input });
        var failure = Assert.IsType<ParseFailure<int>>(result);

        Assert.NotNull(failure.Error);
        Assert.IsType<ValidationError>(failure.Error);
        Assert.Contains("count", failure.Error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("a")]
    [InlineData("b")]
    public void EnumValidator_AllowsValidValues(string value)
    {
        var domain = new[] { "a", "b" };
        var opt = new Parser.Option<string>("mode", "desc").SetValidator(v =>
            Array.IndexOf(domain, v) >= 0
                ? null
                : new ValidationError("mode is not in the allowed set")
        );
        var parser = Parser.Map<string>((string _) => "mapped", opt.Build());
        var result = parser.Parse(new[] { "--mode", value });
        var success = Assert.IsType<ParseSuccess<string>>(result);

        Assert.Equal("mapped", success.Value);
        Assert.Empty(success.RemainingArgs);
    }

    [Fact]
    public void EnumValidator_RejectsInvalidValues()
    {
        var domain = new[] { "a", "b" };
        var opt = new Parser.Option<string>("mode", "desc").SetValidator(v =>
            Array.IndexOf(domain, v) >= 0
                ? null
                : new ValidationError("mode is not in the allowed set")
        );
        var parser = Parser.Map<string>((string _) => "x", opt.Build());
        var result = parser.Parse(new[] { "--mode", "c" });
        var failure = Assert.IsType<ParseFailure<string>>(result);

        Assert.NotNull(failure.Error);
        Assert.IsType<ValidationError>(failure.Error);
        Assert.Contains("mode", failure.Error.Message, StringComparison.OrdinalIgnoreCase);
    }
}
