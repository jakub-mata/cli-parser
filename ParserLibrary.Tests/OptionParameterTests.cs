using Xunit;
using ParserLibrary;

namespace ParserLibrary.Tests;

public class OptionParameterTests
{
    [Theory]
    [InlineData(new[] { "-f", "json" }, "json", true)]
    [InlineData(new[] { "--format=json" }, "json", true)]
    [InlineData(new[] { "-fjson" }, "json", true)]
    [InlineData(new[] { "-o", "out.txt" }, "out.txt", false)]
    public void Option_VariousSyntaxes_CaptureCorrectValue(string[] args, string expected, bool checkFormat)
    {
        // Arrange
        var parser = Parser.Map<(string format, string output)>(
            (string format, string output) => (format, output),
            new Parser.Option<string>("format", "-f", "Format").Build(),
            new Parser.Option<string>("output", "-o", "Output").Build()
        );

        // Act
        var result = parser.Parse(args);
        var success = Assert.IsType<ParseSuccess<(string format, string output)>>(result);

        // Assert
        var actual = checkFormat ? success.Value.format : success.Value.output;
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Option_MultipleOccurrences_FirstValueWins()
    {
        // Arrange
        var parser = Parser.Map<string>(
            (string format) => format,
            new Parser.Option<string>("format", "-f", "Output format").Build()
        );

        // Act
        var result = parser.Parse(["-f", "json", "-f", "xml"]);

        // Assert
        var success = Assert.IsType<ParseSuccess<string>>(result);
        Assert.Equal("json", success.Value);
    }

    // NOTE: Missing Default method that is mentioned inside README.md.
    // Probably forgotten to implement.
    [Fact]
    public void Option_WithDefaultValue_ReturnsDefaultWhenAbsent()
    {
        // Arrange
        var parser = Parser.Map<string>(
            (string format) => format,
            new Parser.Option<string>("format", "-f", "Output format")
                .AddDefault("plain")
                .Build()
        );

        // Act
        var result = parser.Parse([]);

        // Assert
        var success = Assert.IsType<ParseSuccess<string>>(result);
        Assert.Equal("plain", success.Value);
    }

    [Theory]
    [InlineData("-v")]
    [InlineData("-123")]
    [InlineData("--other")]
    public void Option_ValueStartingWithDash_IsTreatedAsLiteralString(string dashValue)
    {
        // Arrange
        var parser = Parser.Map<(string format, bool verbose)>(
            (string format, bool verbose) => (format, verbose),
            new Parser.Option<string>("format", "-f", "Output format").Build(),
            new Parser.Flag("verbose", "-v", "Verbose").Build()
        );

        // Act
        var result = parser.Parse(["-f", dashValue]);

        // Assert
        var success = Assert.IsType<ParseSuccess<(string format, bool verbose)>>(result);
        Assert.Equal(dashValue, success.Value.format);
        Assert.False(success.Value.verbose);
    }

    [Theory]
    [InlineData("-f")]
    [InlineData("--format")]
    public void Option_MissingParameterValue_ReturnsParseFailure(params string[] args)
    {
        // Arrange
        var parser = Parser.Map<string>(
            (string format) => format,
            new Parser.Option<string>("format", "-f", "Output format").Build()
        );

        // Act
        var result = parser.Parse(args);

        // Assert
        Assert.IsType<ParseFailure<string>>(result);
    }

    [Theory]
    [InlineData("-v", "unexpected")]
    [InlineData("--verbose", "unexpected")]
    public void Flag_GivenUnmatchedValue_ReturnsParseSuccess(params string[] args)
    {
        // Arrange
        var parser = Parser.Map<bool>(
            (bool verbose) => verbose,
            new Parser.Flag("verbose", "-v", "Verbose").Build()
        );

        // Act
        var result = parser.Parse(args);

        // Assert
        Assert.IsType<ParseSuccess<bool>>(result);
        var success = (ParseSuccess<bool>)result;
        Assert.Single(success.GetRemainingArgs());
        Assert.Equal("unexpected", success.GetRemainingArgs()[0]);
    }

    // Note: Additional tests to consider:
    // (I am not really sure if these are valid scenarios, but worth to consider)
    //[Fact]
    //public void Option_WithTupleType_CapturesMultipleValues()
    //{
    //    // Arrange
    //    var parser = Parser.Map<(int x, int y)>(
    //        ((int x, int y) point) => point,
    //        new Parser.Option<(int, int)>("point", "-p", "A 2D coordinate").Build()
    //    );

    //    // Act
    //    var result = parser.Parse(["-p", "10", "20"]);

    //    // Assert
    //    // Option 1 - Pass
    //    var success = Assert.IsType<ParseSuccess<(int x, int y)>>(result);
    //    Assert.Equal(10, success.Value.x);
    //    Assert.Equal(20, success.Value.y);
    //    // Option 2 - Fail
    //    Assert.IsType<ParseFailure<(int x, int y)>>(result);
    //}

    //[Fact]
    //public void Option_WithArrayType_CapturesAllSubsequentValues()

    //{
    //    // Arrange
    //    var parser = Parser.Map<int[]>(
    //        (int[] values) => values,
    //        new Parser.Option<int[]>("list", "-l", "Numbers").Build()
    //    );

    //    // Act
    //    var result = parser.Parse(["-l", "1", "2", "3"]);

    //    // Assert
    //    // Option 1 - Pass
    //    var success = Assert.IsType<ParseSuccess<int[]>>(result);
    //    Assert.Equal(new[] { 1, 2, 3 }, success.Value);
    //    // Option 2 - Fail
    //    Assert.IsType<ParseFailure<int[]>>(result);
    //}
}