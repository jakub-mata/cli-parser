using ParserLibrary;
using Xunit;

namespace ParserLibrary.Tests;

public class ParserParseTests
{
    // Value we expect from Parse_ReturnsResult
    private const int ExpectedMappedValue = 123;

    [Theory]
    [InlineData("input")]
    [InlineData("--unknown")]
    public void Parse_ReturnsResult_AndPreservesAllArguments(string input)
    {
        var parser = Parser.Map<int>(() => ExpectedMappedValue);
        var result = parser.Parse(new[] { input, "file.txt", "--x" });

        var success = Assert.IsType<ParseSuccess<int>>(result);

        Assert.NotNull(success.RemainingArgs);
        var remaining = success.GetRemainingArgs();
        Assert.Equal(3, remaining.Length);
        Assert.Contains(input, remaining);
        Assert.Contains("file.txt", remaining);
        Assert.Contains("--x", remaining);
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

        var remaining = success.GetRemainingArgs();
        Assert.NotSame(original, remaining);

        Assert.Equal(original.Length, remaining.Length);
        Assert.Equal(original, remaining);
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
    public void Parse_UnknownOption_DoesNotMatchKnownOption()
    {
        // Unknown options are not validated by an Option<string>("config") parser,
        // since the option doesn't match, is not required, and has no default,
        // a MatchFailure is returned
        var option = new Parser.Option<string>("config", "desc");
        var parser = option.Build();

        var result = parser.Parse(new[] { "--does-not-exist", "123" });
        Assert.IsType<MatchFailure<string>>(result);
    }

     [Fact]
    public void Parse_RequiredOption_MissingInput_ReturnsFailureWithError()
    {
        var option = new Parser.Option<int>("count", "desc").Required();
        var parser = option.Build();
        var result = parser.Parse(Array.Empty<string>());
        var failure = Assert.IsType<ParseFailure<int>>(result);

        Assert.NotNull(failure.Error);
        Assert.IsType<MissingRequired>(failure.Error);
        Assert.Contains("required", failure.Error.Description!, StringComparison.OrdinalIgnoreCase);
    }
}
