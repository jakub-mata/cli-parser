using ParserLibrary;
using Xunit;

namespace ParserLibrary.Tests;

public class ErrorHandlingTests
{
    [Theory]
    [InlineData("--format", "json")]
    [InlineData()]
    public void Setting_RequiredNotProvided_ReturnsParseFailure(params string[] args)
    {
        // Arrange
        var parser = Parser.Map<(string, string)>(
            (string format, string command) => (format, command),
            new Parser.Option<string>("format", "-f", "Output format").Build(),
            new Parser.PositionalArgument<string>("command", "Command to run").Required().Build()
        );

        // Act
        var result = parser.Parse(args);

        // Assert
        var failure = Assert.IsType<ParseFailure<(string, string)>>(result);
        Assert.IsType<MissingRequired>(failure.Error);
    }

    // I did not find any specific info about how unrecognized options are handled.
    // In case they are ignored, this test should be removed/updated.
    [Theory]
    [InlineData("--xyz")]
    [InlineData("-Z")]
    public void ParseFailure_UnrecognizedOption_ReturnsParseFailure(params string[] args)
    {
        // Arrange
        var parser = Parser.Map<bool>(
            (bool verbose) => verbose,
            new Parser.Flag("verbose", "-v", "Verbose").Build()
        );

        // Act
        var result = parser.Parse(args);

        // Assert
        Assert.IsType<ParseFailure<bool>>(result);
    }

    [Theory]
    [InlineData("unknowncmd")]
    [InlineData("badsubcommand")]
    public void UnrecognizedSubcommand_ReturnsMatchFailure(params string[] args)
    {
        // Arrange
        var buildArgsParser = Parser.Map<string>(
            (string path) => path,
            new Parser.PositionalArgument<string>("path", "Project path").Required().Build()
        );

        var subcommandParser = Parser.SubCommand("build", buildArgsParser, (string path) => 0, "Build");

        // Act
        var result = subcommandParser.Parse(args);

        // Assert
        Assert.IsType<MatchFailure<Func<int>>>(result);
    }
}