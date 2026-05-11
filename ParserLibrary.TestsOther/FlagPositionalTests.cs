using ParserLibrary;
using Xunit;

namespace ParserLibrary.Tests;

public class FlagPositionalTests
{
    [Theory]
    [InlineData("verbose", "-v")]
    [InlineData("dry-run", "-d")]
    public void Flag_CanBeCreated_WithProvidedAliasAndBuildContract(string name, string alias)
    {
        var flag = new Parser.Flag(name, alias, "desc");
        var built = flag.Build();

        var result = built.Parse(new[] { alias, "sample" });
        var success = Assert.IsType<ParseSuccess<bool>>(result);
        Assert.True(success.Value);
        Assert.Single(success.RemainingArgs);
        Assert.Equal("sample", success.GetRemainingArgs()[0]);
    }

    [Theory]
    [InlineData("input")]
    [InlineData("path")]
    public void PositionalArgument_RequiredBuildsParser(string name)
    {
        var arg = new Parser.PositionalArgument<string>(name, "desc").Required();

        var built = arg.Build();
        var result = built.Parse(System.Array.Empty<string>());
        var failure = Assert.IsType<ParseFailure<string>>(result);
        Assert.NotNull(failure.Error);
        Assert.IsType<MissingRequired>(failure.Error);
        Assert.Contains(
            "required",
            failure.Error.Description!,
            System.StringComparison.OrdinalIgnoreCase
        );
    }
}
