using System;
using ParserLibrary;
using Xunit;

namespace ParserLibrary.Tests;

public class InvalidInputTests
{
    private Parser.Option<string> CreateOption() => new Parser.Option<string>("config", "desc");

    [Theory]
    [InlineData("-")]
    [InlineData("--")]
    [InlineData("")]
    public void AddShortAlias_InvalidFormat_ThrowsArgumentException(string alias)
    {
        var opt = CreateOption();
        var ex = Assert.Throws<ArgumentException>(() => opt.AddShortAlias(alias));
        Assert.NotNull(ex.Message);
        Assert.Contains("alias", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("--")]
    [InlineData("-invalid")]
    public void AddLongAlias_InvalidFormat_ThrowsArgumentException(string alias)
    {
        var opt = CreateOption();
        var ex = Assert.Throws<ArgumentException>(() => opt.AddLongAlias(alias));
        Assert.NotNull(ex.Message);
        Assert.Contains("alias", ex.Message, StringComparison.OrdinalIgnoreCase);
    }
}
