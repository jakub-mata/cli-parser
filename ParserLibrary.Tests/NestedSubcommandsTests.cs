using ParserLibrary;
using Xunit;

namespace ParserLibrary.Tests;

public class NestedSubcommandsTests
{
    private static Parser<string> SimpleStringParser(string name) =>
        Parser.Map<string>(
            (string s) => s,
            new Parser.PositionalArgument<string>(name, name).Required().Build()
        );

    [Theory]
    [InlineData("build", 0)]
    [InlineData("test", 1)]
    public void Or_EachSubcommand_MatchesCorrectHandler(string cmd, int expectedExitCode)
    {
        // Arrange
        var parser = Parser
            .SubCommand("build", SimpleStringParser("path"), _ => 0, "Build")
            .Or(Parser.SubCommand("test", SimpleStringParser("path"), _ => 1, "Test"));

        // Act
        var result = parser.Parse([cmd, "mypath"]);

        // Assert
        var success = Assert.IsType<ParseSuccess<Func<int>>>(result);
        Assert.Equal(expectedExitCode, success.Value());
    }

    [Fact]
    public void Or_UnrecognizedSubcommand_ReturnsMatchFailure()
    {
        // Arrange
        var parser = Parser
            .SubCommand("build", SimpleStringParser("path"), _ => 0, "Build")
            .Or(Parser.SubCommand("test", SimpleStringParser("path"), _ => 1, "Test"));

        // Act
        var result = parser.Parse(["unknown", "mypath"]);

        // Assert
        Assert.IsType<MatchFailure<Func<int>>>(result);
    }

    [Fact]
    public void Nested_TwoLevels_ResolvesCorrectLeafHandler()
    {
        // Arrange
        var addParser = Parser.SubCommand(
            "add",
            SimpleStringParser("name"),
            (string name) => 42,
            "Add a new remote"
        );

        var rootParser = Parser.SubCommand(
            "remote",
            addParser,
            (Func<int> innerFunc) => innerFunc(),
            "Remote management"
        );

        // Act
        var result = rootParser.Parse(["remote", "add", "origin"]);

        // Assert
        var success = Assert.IsType<ParseSuccess<Func<int>>>(result);
        Assert.Equal(42, success.Value());
    }

    [Fact]
    public void WithGlobals_GlobalAndSubcommandArgs_BothReachHandler()
    {
        // Arrange
        string capturedPath = "";
        string capturedOutput = "";

        var globalParser = Parser.Map<string>(
            (string output) => output,
            new Parser.Option<string>("output", "-o", "Output").Build()
        );
        var subcommandParser = Parser.SubCommand<string, string>(
            "build",
            SimpleStringParser("path"),
            (output, path) =>
            {
                capturedOutput = output;
                capturedPath = path;
                return 0;
            },
            "Build"
        );

        // Act
        var result = subcommandParser
            .WithGlobals(globalParser)
            .Parse(["-o", "dist", "build", "src/"]);

        // Assert
        var success = Assert.IsType<ParseSuccess<Func<int>>>(result);
        success.Value();

        Assert.Equal("dist", capturedOutput);
        Assert.Equal("src/", capturedPath);
    }
}
