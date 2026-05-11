namespace ParserLibrary.InHouseTests;

public class MapTests
{
    private record struct BuildSettings(string Path, string Config, bool NoCache);

    [Fact]
    public void Map_WithValidArguments_PopulatesRecordCorrectly()
    {
        // Arrange
        var parser = Parser.Map<BuildSettings>(
            (string path, string config, bool cache) => new BuildSettings(path, config, cache),
            new Parser.PositionalArgument<string>("path", "Project path").Required().Build(),
            new Parser.Option<string>("config", "-c", "Config").Build(),
            new Parser.Flag("no-cache", "Disable cache").Build()
        );

        string[] args = ["-c", "Release", "./my-proj", "--no-cache"];

        // Act
        var result = parser.Parse(args);

        // Assert
        var success = Assert.IsType<ParseSuccess<BuildSettings>>(result);
        Assert.Equal("./my-proj", success.Value.Path);
        Assert.Equal("Release", success.Value.Config);
        Assert.True(success.Value.NoCache);
    }

    [Fact]
    public void Map_WithTypeMismatch_ReturnsTypeCastError()
    {
        // Arrange: The delegate expects an 'int', but the parser returns a 'string'
        var parser = Parser.Map<BuildSettings>(
            (int badType, string config, bool cache) =>
                new BuildSettings(badType.ToString(), config, cache),
            new Parser.PositionalArgument<string>("path", "Path").Build(), // String here!
            new Parser.Option<string>("config", "-c", "Config").Build(),
            new Parser.Flag("no-cache", "Disable cache").Build()
        );

        string[] args = ["./path"];

        // Act
        var result = parser.Parse(args);

        // Assert
        var failure = Assert.IsType<ParseFailure<BuildSettings>>(result);
        Assert.IsType<TypeCastError>(failure.Error);
    }
}
