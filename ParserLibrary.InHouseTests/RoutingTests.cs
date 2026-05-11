namespace ParserLibrary.InHouseTests;

using System;

public class RoutingTests
{
    public record PushSettings(string Remote);

    public record CommitSettings(string Message);

    [Fact]
    public void SubCommand_WithValidCommandName_RoutesCorrectly()
    {
        // Arrange
        bool wasCalled = false;
        var commitParser = Parser.Map<CommitSettings>(
            (string msg) => new CommitSettings(msg),
            new Parser.Option<string>("message", "-m", "Msg").Required().Build()
        );

        var appParser = Parser.SubCommand(
            "commit",
            commitParser,
            (settings) =>
            {
                wasCalled = true;
                return 0;
            },
            "Commits code"
        );

        string[] args = ["commit", "-m", "Fix bug"];

        // Act
        var result = appParser.Parse(args);

        // Assert
        var success = Assert.IsType<ParseSuccess<Func<int>>>(result);

        // Execute the returned callback
        int exitCode = success.Value();
        Assert.Equal(0, exitCode);
        Assert.True(wasCalled);
    }

    [Fact]
    public void OrCombinator_FallsThroughOnMatchFailure()
    {
        // Arrange
        var pushParser = Parser.SubCommand(
            "push",
            Parser.Map<PushSettings>(
                (string r) => new PushSettings(r),
                new Parser.PositionalArgument<string>("remote", "r").Build()
            ),
            (s) => 1,
            "Push"
        );

        var commitParser = Parser.SubCommand(
            "commit",
            Parser.Map<CommitSettings>(
                (string m) => new CommitSettings(m),
                new Parser.Option<string>("message", "-m", "msg").Build()
            ),
            (s) => 2,
            "Commit"
        );

        var router = pushParser.Or(commitParser);

        string[] args = ["commit", "-m", "Msg"];

        // Act
        var result = router.Parse(args);

        // Assert: It should skip 'push' and successfully match 'commit'
        var success = Assert.IsType<ParseSuccess<Func<int>>>(result);
        Assert.Equal(2, success.Value());
    }
}
