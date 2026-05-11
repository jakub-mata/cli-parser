using ParserLibrary;
using Xunit;

namespace ParserLibrary.Tests;

public class ParserParseTests
{
    // Value we expect from Parse_ReturnsResult
    private const int ExpectedMappedValue = 123;

    [Theory]
    [InlineData("--help")]
    [InlineData("input")]
    public void Parse_ReturnsResult_AndPreservesAllArguments(string input)
    {
        var parser = Parser.Map<int>(() => ExpectedMappedValue);
        var result = parser.Parse(new[] { input, "file.txt", "--x" });

        var success = Assert.IsType<ParseSuccess<int>>(result);

        Assert.NotNull(success.RemainingArgs);
        Assert.Equal(3, success.RemainingArgs.Length);
        Assert.Contains(input, success.RemainingArgs);
        Assert.Contains("file.txt", success.RemainingArgs);
        Assert.Contains("--x", success.RemainingArgs);
    }

    [Fact]
    public void Parse_ReturnsSuccess_WhenNoArgumentsProvided()
    {
        var parser = Parser.Map<int>(() => ExpectedMappedValue);
        var result = parser.Parse(Array.Empty<string>());
        var success = Assert.IsType<ParseSuccess<int>>(result);

        Assert.Equal(ExpectedMappedValue, success.Value);
        Assert.NotNull(success.RemainingArgs);
        Assert.Empty(success.RemainingArgs);
    }

    [Fact]
    public void Parse_ReturnsNewArrayWithSameContent()
    {
        var original = new[] { "--a", "--b" };

        var parser = Parser.Map<int>(() => ExpectedMappedValue);
        var result = parser.Parse(original);

        var success = Assert.IsType<ParseSuccess<int>>(result);

        Assert.NotSame(original, success.RemainingArgs);

        Assert.Equal(original.Length, success.RemainingArgs.Length);
        Assert.Equal(original, success.RemainingArgs);
    }

    [Fact]
    public void ParseFailure_IsProducedByInvalidParseFlow()
    {
        var option = new Parser.Option<int>("count", "desc");
        var parser = option.Build();
        var result = parser.Parse(new[] { "--count", "not-a-number" });
        var failure = Assert.IsType<ParseFailure<int>>(result);

        Assert.NotNull(failure.Error);
        Assert.IsType<TypeCastError>(failure.Error);
        Assert.Contains("not-a-number", failure.Error.Message);
    }

    [Fact]
    public void Parse_UnknownOption_MustNotBeTreatedAsValidOption()
    {
        var option = new Parser.Option<int>("count", "desc");
        var parser = option.Build();

        var result = parser.Parse(new[] { "--does-not-exist", "123" });
        var failure = Assert.IsType<ParseFailure<int>>(result);

        Assert.NotNull(failure.Error);

        Assert.Contains("--does-not-exist", failure.Error.Message);
        Assert.DoesNotContain("123", failure.Error.Message);
    }

     [Fact]
    public void Parse_RequiredOption_MissingInput_ReturnsFailureWithError()
    {
        var option = new Parser.Option<int>("count", "desc").Required();
        var parser = option.Build();
        var result = parser.Parse(Array.Empty<string>());
        var failure = Assert.IsType<ParseFailure<int>>(result);

        Assert.NotNull(failure.Error);
        Assert.Contains("required", failure.Error.Message, StringComparison.OrdinalIgnoreCase);
    }
}