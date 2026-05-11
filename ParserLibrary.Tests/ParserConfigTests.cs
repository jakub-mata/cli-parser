using ParserLibrary;
using Xunit;

namespace ParserLibrary.Tests;

public class ParserConfigTests
{
    [Theory]
    [InlineData("v")]
    [InlineData("-vv")]
    [InlineData("--v")]
    [InlineData("-")]
    public void AddShortAlias_InvalidFormat_ThrowsArgumentException(string alias)
    {
        Assert.Throws<ArgumentException>(() =>
            new Parser.Flag("verbose", "Verbose").AddShortAlias(alias).Build()
        );
    }

    [Theory]
    [InlineData("-v")]
    [InlineData("v")]
    [InlineData("---v")]
    [InlineData("--")]
    public void AddLongAlias_InvalidFormat_ThrowsArgumentException(string alias)
    {
        Assert.Throws<ArgumentException>(() =>
            new Parser.Flag("verbose", "Verbose").AddLongAlias(alias).Build()
        );
    }

    [Fact]
    public void ParserBuilder_DuplicateAliasesAcrossSettings_ThrowsException()
    {
        // Arrange
        var flag1 = new Parser.Flag("verbose", "-v", "Verbose").Build();
        var flag2 = new Parser.Flag("version", "-v", "Version").Build();

        // Act & Assert
        Assert.ThrowsAny<Exception>(() =>
            Parser.Map<Tuple<(bool, bool)>>(
                (bool verbose, bool version) => (verbose, version),
                flag1,
                flag2
            )
        );
    }

    [Theory]
    [InlineData("-h")]
    [InlineData("--help")]
    public void ParserBuilder_OverwritingReservedHelp_ThrowsException(string alias)
    {
        // Arrange
        var builder = new Parser.Flag("randomFlag", "A random flag");

        // Act & Assert
        Assert.ThrowsAny<Exception>(() =>
        {
            if (alias.StartsWith("--"))
                builder.AddLongAlias(alias).Build();
            else
                builder.AddShortAlias(alias).Build();
        });
    }

    [Fact]
    public void ParserBuilder_FlagMarkedAsRequired_ThrowsException()
    {
        Assert.ThrowsAny<Exception>(() => new Parser.Flag("verbose", "Verbose").Required().Build());
    }

    [Fact]
    public void Map_TypeMismatchWithSettingsRecord_ThrowsRuntimeException()
    {
        var parser = Parser.Map<string>(
            (string value) => value,
            new Parser.Option<int>("count", "-n", "Count").Build()
        );

        var result = parser.Parse(["-n", "42"]);
        var failure = Assert.IsType<ParseFailure<string>>(result);
        Assert.IsType<TypeCastError>(failure.Error);
    }

    [Theory]
    [InlineData("", "Valid description")]
    [InlineData("valid-name", "")]
    [InlineData(" ", " ")]
    public void Option_WithEmptyNameOrDescription_ThrowsArgumentException(
        string name,
        string description
    )
    {
        Assert.Throws<ArgumentException>(() =>
        {
            new Parser.Option<int>(name, description).Build();
        });
    }
}
