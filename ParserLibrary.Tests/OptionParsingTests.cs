using ParserLibrary;
using Xunit;

namespace ParserLibrary.Tests;

public class OptionParsingTests
{
    [Theory]
    [InlineData(new string[] { "-v" }, true)]
    [InlineData(new string[] { "--verbose" }, true)]
    [InlineData(new string[] { }, false)]
    public void Flag_Presence_ReturnsExpectedValue(string[] args, bool expected)
    {
        // Arrange
        var parser = Parser.Map<bool>(
            (bool verbose) => verbose,
            new Parser.Flag("verbose", "-v", "Verbose").Build()
        );

        // Act
        var result = parser.Parse(args);

        // Assert
        var success = Assert.IsType<ParseSuccess<bool>>(result);
        Assert.Equal(expected, success.Value);
    }

    [Theory]
    [InlineData("-v", "-p")]
    [InlineData("--verbose", "--portability")]
    [InlineData("-vp")]
    [InlineData("-pv")]
    public void Flag_MultipleCombined_AreAllRecognized(params string[] args)
    {
        // Arrange
        var parser = Parser.Map<(bool verbose, bool portability)>(
            (bool verbose, bool portability) => (verbose, portability),
            new Parser.Flag("verbose", "-v", "Verbose").Build(),
            new Parser.Flag("portability", "-p", "Portability").Build()
        );

        // Act
        var result = parser.Parse(args);

        // Assert
        var success = Assert.IsType<ParseSuccess<(bool verbose, bool portability)>>(result);
        Assert.True(success.Value.verbose);
        Assert.True(success.Value.portability);
    }

    public static IEnumerable<object[]> AliasEquivalenceData =>
        [
            [new[] { "-f", "json" }, "json"],
            [new[] { "--format", "json" }, "json"],
            [new[] { "--format=json" }, "json"],
        ];

    [Theory]
    [MemberData(nameof(AliasEquivalenceData))]
    public void Option_WithBothShortAndLongAliases_AreEquivalent(string[] args, string expected)
    {
        // Arrange
        var parser = Parser.Map<string>(
            (string format) => format,
            new Parser.Option<string>("format", "-f", "Output format").Build()
        );

        // Act
        var result = parser.Parse(args);

        // Assert
        var success = Assert.IsType<ParseSuccess<string>>(result);
        Assert.Equal(expected, success.Value);
    }

    [Fact]
    public void Option_WithAdditionalLongAlias_IsRecognized()
    {
        // Arrange
        var parser = Parser.Map<string>(
            (string format) => format,
            new Parser.Option<string>("format", "-f", "Output format").AddLongAlias("--fmt").Build()
        );

        // Act
        var result = parser.Parse(["--fmt", "json"]);

        // Assert
        var success = Assert.IsType<ParseSuccess<string>>(result);
        Assert.Equal("json", success.Value);
    }

    [Theory]
    [InlineData("-v", "-V")]
    [InlineData("-f", "-F")]
    public void Option_CaseSensitivity_DistinguishesBetweenLowerAndUpper(string lower, string upper)
    {
        // Arrange
        var parser = Parser.Map<(bool lowerFlag, bool upperFlag)>(
            (bool lowerFlag, bool upperFlag) => (lowerFlag, upperFlag),
            new Parser.Flag("lower", lower, "Lower flag").Build(),
            new Parser.Flag("upper", upper, "Upper flag").Build()
        );

        // Act
        var lowerResult = parser.Parse([lower]);
        var upperResult = parser.Parse([upper]);

        // Assert
        var lowerSuccess = Assert.IsType<ParseSuccess<(bool lowerFlag, bool upperFlag)>>(
            lowerResult
        );
        Assert.True(lowerSuccess.Value.lowerFlag);
        Assert.False(lowerSuccess.Value.upperFlag);

        var upperSuccess = Assert.IsType<ParseSuccess<(bool lowerFlag, bool upperFlag)>>(
            upperResult
        );
        Assert.False(upperSuccess.Value.lowerFlag);
        Assert.True(upperSuccess.Value.upperFlag);
    }
}
