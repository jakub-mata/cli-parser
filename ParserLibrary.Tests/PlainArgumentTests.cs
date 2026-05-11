using ParserLibrary;
using Xunit;

namespace ParserLibrary.Tests;

public class PlainArgumentTests
{
    [Theory]
    [InlineData(new[] { "first", "second" }, "first", "second")]
    [InlineData(new[] { "alpha", "beta" }, "alpha", "beta")]
    [InlineData(new[] { "one", "two" }, "one", "two")]
    public void PositionalArgument_MultipleArgs_AreAssignedInOrder(
        string[] args,
        string expectedFirst,
        string expectedSecond
    )
    {
        // Arrange
        var parser = Parser.Map<(string a, string b)>(
            (string a, string b) => (a, b),
            new Parser.PositionalArgument<string>("first", "First argument").Required().Build(),
            new Parser.PositionalArgument<string>("second", "Second argument").Required().Build()
        );

        // Act
        var result = parser.Parse(args);

        // Assert
        var success = Assert.IsType<ParseSuccess<(string a, string b)>>(result);
        Assert.Equal(expectedFirst, success.Value.a);
        Assert.Equal(expectedSecond, success.Value.b);
    }

    public static IEnumerable<object[]> VariadicArgsData =>
        [
            [new[] { "cmd", "a" }, new[] { "a" }],
            [new[] { "cmd", "a", "b" }, new[] { "a", "b" }],
            [new[] { "cmd", "a", "b", "c" }, new[] { "a", "b", "c" }],
        ];

    [Theory]
    [MemberData(nameof(VariadicArgsData))]
    public void PositionalArgument_VariadicArray_CapturesAllTrailingArgs(
        string[] args,
        string[] expectedTrailing
    )
    {
        // Arrange
        var parser = Parser.Map<string>(
            (string command) => (command),
            new Parser.PositionalArgument<string>("command", "Command to run").Required().Build()
        );

        // Act
        var result = parser.Parse(args);

        // Assert
        var success = Assert.IsType<ParseSuccess<string>>(result);
        Assert.Equal("cmd", success.Value);
        Assert.Equal(expectedTrailing, success.GetRemainingArgs());
    }

    [Fact]
    public void PositionalArgument_RequiredButMissing_ReturnsParseFailure()
    {
        // Arrange
        var parser = Parser.Map<string>(
            (string command) => command,
            new Parser.PositionalArgument<string>("command", "Command to run").Required().Build()
        );

        // Act
        var result = parser.Parse([]);

        // Assert
        Assert.IsType<ParseFailure<string>>(result);
    }

    [Theory]
    [InlineData(new[] { "cmd", "--", "-v" }, new[] { "-v" })]
    [InlineData(new[] { "cmd", "--", "-a", "-b" }, new[] { "-a", "-b" })]
    [InlineData(
        new[] { "cmd", "pre-terminator", "--", "--flag" },
        new[] { "pre-terminator", "--flag" }
    )]
    public void Delimiter_DoubleDash_ForcesArgumentsToPlain(string[] args, string[] expected)
    {
        // Arrange
        var parser = Parser.Map<string>(
            (string cmd) => cmd,
            new Parser.PositionalArgument<string>("args", "Args").Build()
        );

        // Act
        var result = parser.Parse(args);
        var success = Assert.IsType<ParseSuccess<string>>(result);

        // Assert
        Assert.Equal(expected, success.GetRemainingArgs());
    }

    [Theory]
    [InlineData("mycommand", "-v")]
    [InlineData("-v", "mycommand")]
    public void MixedInput_OptionsAndPlainArgsInterleaved_ParsesCorrectly(params string[] args)
    {
        // Arrange
        var parser = Parser.Map<(bool verbose, string command)>(
            (bool verbose, string command) => (verbose, command),
            new Parser.Flag("verbose", "-v", "Verbose").Build(),
            new Parser.PositionalArgument<string>("command", "Command").Required().Build()
        );

        // Act
        var result = parser.Parse(args);

        // Assert
        var success = Assert.IsType<ParseSuccess<(bool verbose, string command)>>(result);
        Assert.True(success.Value.verbose);
        Assert.Equal("mycommand", success.Value.command);
    }
}
