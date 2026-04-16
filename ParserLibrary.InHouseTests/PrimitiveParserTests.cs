namespace ParserLibrary.InHouseTests;

public class PrimitiveParserTests
{
    [Theory]
    [InlineData("build", "Release")]
    [InlineData("config", "Release")]
    public void Option_WithValidAlias_ReturnsSuccess(string flag, string value)
    {
        // Arrange
        var parser = new Parser.Option<string>(flag, "Build config").Build();
        string[] args = [$"--{flag}", value];

        // Act
        var result = parser.Parse(args);

        // Assert
        var success = Assert.IsType<ParseSuccess<string>>(result);
        Assert.Equal("Release", success.Value);
        Assert.Empty(success.RemainingArgs);
    }

    [Fact]
    public void Option_MissingRequiredValue_ReturnsFailure()
    {
        // Arrange
        var parser = new Parser.Option<string>("config", "Build config").Build();
        string[] args = ["--config"]; // Missing value

        // Act
        var result = parser.Parse(args);

        // Assert
        var failure = Assert.IsType<ParseFailure<string>>(result);
        Assert.IsType<MissingRequired>(failure.Error);
    }

    [Theory]
    [InlineData("Release")]
    [InlineData("H")]
    public void Option_MissingEntirely_FallsBackToDefault(string fallback)
    {
        // Arrange
        var parser = new Parser.Option<string>("config", "Build config")
            .AddDefault(fallback)
            .Build();
            
        string[] args = ["--unrelated-flag"];

        // Act
        var result = parser.Parse(args);

        // Assert
        var success = Assert.IsType<ParseSuccess<string>>(result);
        Assert.Equal(fallback, success.Value);
        Assert.Single(success.RemainingArgs); // The unrelated flag is left untouched
    }

    [Theory]
    [InlineData("-v")]
    [InlineData("--verbose")]
    public void Flag_WhenPresent_ReturnsTrue(string flag)
    {
        // Arrange
        var parser = new Parser.Flag("verbose", "-v", "Loud output").Build();
        string[] args = [flag];

        // Act
        var result = parser.Parse(args);

        // Assert
        var success = Assert.IsType<ParseSuccess<bool>>(result);
        Assert.True(success.Value);
    }

    [Fact]
    public void PositionalArgument_ExtractsFirstValueToken()
    {
        // Arrange
        var parser = new Parser.PositionalArgument<string>("path", "Project path").Build();
        string[] args = ["-v", "--config", "Debug", "./src/project.csproj"];

        // Act
        var result = parser.Parse(args);

        // Assert
        var success = Assert.IsType<ParseSuccess<string>>(result);
        Assert.Equal("Debug", success.Value); // Takes precedence over option since it is not defined
        
        // It should have left the options alone
        Assert.Equal(3, success.RemainingArgs.Count); 
    }
}