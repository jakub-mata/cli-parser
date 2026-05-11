using ParserLibrary;
using Xunit;

namespace ParserLibrary.Tests;

public class RunTests
{
    private static Parser<Func<int>> BuildSubcommandParser(Func<int> handler)
    {
        var subParser = Parser.Map<string>(
            (string path) => path,
            new Parser.PositionalArgument<string>("path", "Path").Required().Build()
        );
        return Parser.SubCommand("build", subParser, _ => handler(), "Build");
    }

    [Fact]
    public void Run_OnParseSuccess_InvokesHandlerAndReturnsItsExitCode()
    {
        // Arrange
        bool handlerCalled = false;
        var parser = BuildSubcommandParser(() =>
        {
            handlerCalled = true;
            return 42;
        });

        // Act
        var result = parser.Parse(["build", "mypath"]);
        var exitCode = parser.Run(result);

        // Assert
        Assert.True(handlerCalled);
        Assert.Equal(42, exitCode);
    }

    [Theory]
    [InlineData("build")]
    [InlineData("unknown", "path")]
    public void Run_OnFailure_DoesNotInvokeHandlerAndReturnsNonZero(params string[] args)
    {
        // Arrange
        bool handlerCalled = false;
        var parser = BuildSubcommandParser(() =>
        {
            handlerCalled = true;
            return 0;
        });

        // Act
        var result = parser.Parse(args);
        var exitCode = parser.Run(result);

        // Assert
        Assert.False(handlerCalled);
        Assert.NotEqual(0, exitCode);
    }
}
