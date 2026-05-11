using ParserLibrary;
using Xunit;

namespace ParserLibrary.Tests;

public class OptionAliasTests
{
    [Theory]
    [InlineData("config", "-c")]
    [InlineData("file", "-f")]
    public void Option_AddShortAlias_WorksAndParses(string name, string alias)
    {
        var opt = new Parser.Option<string>(name, "desc")
            .AddShortAlias(alias);

        var parser = opt.Build();

        var result = parser.Parse(new[] { alias, "value" });

        var success = Assert.IsType<ParseSuccess<string>>(result);

        Assert.Equal("value", success.Value);
    }

    [Theory]
    [InlineData("config", "--cfg")]
    [InlineData("file", "--file")]
    public void Option_AddLongAlias_WorksAndParses(string name, string alias)
    {
        var opt = new Parser.Option<string>(name, "desc")
            .AddLongAlias(alias);

        var parser = opt.Build();

        var result = parser.Parse(new[] { alias, "value" });

        var success = Assert.IsType<ParseSuccess<string>>(result);

        Assert.Equal("value", success.Value);
    }

    [Theory]
    [InlineData("-c")]
    [InlineData("--config")]
    public void Flag_Alias_IsRecognized(string alias)
    {
        var flag = new Parser.Flag("config", "-c", "desc");
        var parser = flag.Build();

        var result = parser.Parse(new[] { alias });

        var success = Assert.IsType<ParseSuccess<bool>>(result);

        Assert.True(success.Value);
        Assert.Empty(success.RemainingArgs);
    }

    [Theory]
    [InlineData("-v")]
    public void Flag_WithAlias_ParsesCorrectly(string alias)
    {
        var flag = new Parser.Flag("verbose", alias, "desc");
        var parser = flag.Build();

        var result = parser.Parse(new[] { alias });

        var success = Assert.IsType<ParseSuccess<bool>>(result);

        Assert.True(success.Value);
    }

    [Theory]
    [InlineData("verbose", "-v")]
    [InlineData("dry-run", "-d")]
    public void Flag_WithShortAlias_Works(string name, string alias)
    {
        var flag = new Parser.Flag(name, alias, "desc");
        var parser = flag.Build();

        var result = parser.Parse(new[] { alias });

        var success = Assert.IsType<ParseSuccess<bool>>(result);

        Assert.True(success.Value);
    }
}