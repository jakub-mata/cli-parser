namespace ParserLibrary.InHouseTests;

using System;

public class EdgeCaseTests
{
    private record struct AppSettings(string Path, int Count, bool Verbose);

    // -------------------------------------------------------------------------
    // Required / missing arguments
    // -------------------------------------------------------------------------

    [Fact]
    public void Option_RequiredAndMissing_ReturnsMissingRequired()
    {
        // Arrange
        var parser = new Parser.Option<string>("config", "-c", "Build config")
            .Required()
            .Build();

        // Act
        var result = parser.Parse([]);

        // Assert
        var failure = Assert.IsType<ParseFailure<string>>(result);
        Assert.IsType<MissingRequired>(failure.Error);
    }

    [Fact]
    public void Option_RequiredButValueMissing_ReturnsMissingRequired()
    {
        // Arrange: the option is present but its required value is not supplied.
        var parser = new Parser.Option<string>("config", "-c", "Build config")
            .Required()
            .Build();

        // Act
        var result = parser.Parse(["--config"]);

        // Assert
        var failure = Assert.IsType<ParseFailure<string>>(result);
        Assert.IsType<MissingRequired>(failure.Error);
    }

    [Fact]
    public void PositionalArgument_RequiredAndMissing_ReturnsMissingRequired()
    {
        // Arrange
        var parser = new Parser.PositionalArgument<string>("path", "Project path")
            .Required()
            .Build();

        // Act
        var result = parser.Parse([]);

        // Assert
        var failure = Assert.IsType<ParseFailure<string>>(result);
        Assert.IsType<MissingRequired>(failure.Error);
    }

    [Fact]
    public void PositionalArgument_OptionalAndMissing_ReturnsMatchFailure()
    {
        // Arrange
        var parser = new Parser.PositionalArgument<string>("path", "Project path").Build();

        // Act
        var result = parser.Parse([]);

        // Assert
        Assert.IsType<MatchFailure<string>>(result);
    }

    // -------------------------------------------------------------------------
    // Type-cast failures
    // -------------------------------------------------------------------------

    [Fact]
    public void Option_NonNumericValueForIntOption_ReturnsTypeCastError()
    {
        // Arrange
        var parser = new Parser.Option<int>("count", "-n", "Iteration count").Build();

        // Act
        var result = parser.Parse(["--count", "not-a-number"]);

        // Assert
        var failure = Assert.IsType<ParseFailure<int>>(result);
        Assert.IsType<TypeCastError>(failure.Error);
    }

    [Fact]
    public void PositionalArgument_NonNumericValueForIntArg_ReturnsTypeCastError()
    {
        // Arrange
        var parser = new Parser.PositionalArgument<int>("count", "Count").Build();

        // Act
        var result = parser.Parse(["abc"]);

        // Assert
        var failure = Assert.IsType<ParseFailure<int>>(result);
        Assert.IsType<TypeCastError>(failure.Error);
    }

    // -------------------------------------------------------------------------
    // Short-option compact / short-group behavior
    // -------------------------------------------------------------------------

    [Fact]
    public void Flag_InShortGroup_IsExtractedAndOthersRemain()
    {
        // Arrange: "-vq" with -v defined should consume only the 'v' character.
        var parser = new Parser.Flag("verbose", "-v", "Loud output").Build();

        // Act
        var result = parser.Parse(["-vq"]);

        // Assert
        var success = Assert.IsType<ParseSuccess<bool>>(result);
        Assert.True(success.Value);
        Assert.Single(success.RemainingArgs); // "-q" residue should remain
    }

    // -------------------------------------------------------------------------
    // Aliases
    // -------------------------------------------------------------------------

    [Fact]
    public void Option_AddLongAlias_MatchesAlternateLongName()
    {
        // Arrange: a registered long alias should be recognized in addition
        // to the canonical "--<name>" form.
        var aliasParser = new Parser.Option<string>("config", "-c", "Build config");
        aliasParser.AddLongAlias("--cfg");
        var parser = aliasParser.Build();

        // Act
        var result = parser.Parse(["--cfg", "Debug"]);

        // Assert
        var success = Assert.IsType<ParseSuccess<string>>(result);
        Assert.Equal("Debug", success.Value);
    }

    [Fact]
    public void Option_AddShortAlias_WithInvalidFormat_Throws()
    {
        // Arrange
        var option = new Parser.Option<string>("config", "Build config");

        // Act + Assert: short aliases must be "-X" (exactly two chars).
        Assert.Throws<ArgumentException>(() => option.AddShortAlias("-cc"));
    }

    [Fact]
    public void Option_AddLongAlias_WithInvalidFormat_Throws()
    {
        // Arrange
        var option = new Parser.Option<string>("config", "Build config");

        // Act + Assert: long aliases must start with "--" followed by a non-dash.
        Assert.Throws<ArgumentException>(() => option.AddLongAlias("---bad"));
    }

    [Fact]
    public void Flag_RequiredAtBuildTime_Throws()
    {
        // Arrange
        var flag = new Parser.Flag("verbose", "-v", "Loud output");
        flag.Required();

        // Act + Assert
        Assert.Throws<FormatException>(() => flag.Build());
    }

    // -------------------------------------------------------------------------
    // Map composition edge cases
    // -------------------------------------------------------------------------

    [Fact]
    public void Map_RequiredPositionalMissing_PropagatesMissingRequired()
    {
        // Arrange
        var parser = Parser.Map<AppSettings>(
            (string path, int count, bool verbose) => new AppSettings(path, count, verbose),
            new Parser.PositionalArgument<string>("path", "Path").Required().Build(),
            new Parser.Option<int>("count", "-n", "Count").AddDefault(1).Build(),
            new Parser.Flag("verbose", "-v", "Verbose").Build()
        );

        // Act
        var result = parser.Parse([]);

        // Assert
        var failure = Assert.IsType<ParseFailure<AppSettings>>(result);
        Assert.IsType<MissingRequired>(failure.Error);
    }

    [Fact]
    public void Map_AllOptionalAndAbsent_UsesDefaults()
    {
        // Arrange: only the default-bearing option should produce a value when
        // nothing is provided; the rest fall through. We feed a single positional
        // so the Map can assemble a result.
        var parser = Parser.Map<AppSettings>(
            (string path, int count, bool verbose) => new AppSettings(path, count, verbose),
            new Parser.PositionalArgument<string>("path", "Path").Build(),
            new Parser.Option<int>("count", "-n", "Count").AddDefault(42).Build(),
            new Parser.Flag("verbose", "-v", "Verbose").Build()
        );

        // Act
        var result = parser.Parse(["./src"]);

        // Assert
        var success = Assert.IsType<ParseSuccess<AppSettings>>(result);
        Assert.Equal("./src", success.Value.Path);
        Assert.Equal(42, success.Value.Count);
        Assert.False(success.Value.Verbose);
    }

    // -------------------------------------------------------------------------
    // SubCommand / Or routing
    // -------------------------------------------------------------------------

    public record CommitSettings(string Message);
    public record PushSettings(string Remote);

    [Fact]
    public void SubCommand_CommandNameDoesNotMatch_ReturnsMatchFailure()
    {
        // Arrange
        var commitParser = Parser.SubCommand(
            "commit",
            Parser.Map<CommitSettings>(
                (string m) => new CommitSettings(m),
                new Parser.Option<string>("message", "-m", "Msg").Required().Build()
            ),
            (s) => 0,
            "Commit"
        );

        // Act
        var result = commitParser.Parse(["status"]);

        // Assert
        Assert.IsType<MatchFailure<Func<int>>>(result);
    }

    [Fact]
    public void SubCommand_NameMatchesButInnerFails_ReturnsParseFailure()
    {
        // Arrange: 'commit' is matched, but its required -m is missing.
        var commitParser = Parser.SubCommand(
            "commit",
            Parser.Map<CommitSettings>(
                (string m) => new CommitSettings(m),
                new Parser.Option<string>("message", "-m", "Msg").Required().Build()
            ),
            (s) => 0,
            "Commit"
        );

        // Act
        var result = commitParser.Parse(["commit"]);

        // Assert
        Assert.IsType<ParseFailure<Func<int>>>(result);
    }

    [Fact]
    public void Or_NeitherCommandMatches_ReturnsMatchFailure()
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

        // Act
        var result = router.Parse(["status"]);

        // Assert
        Assert.IsType<MatchFailure<Func<int>>>(result);
    }

    [Fact]
    public void Or_FirstHardFails_DoesNotFallThroughToSecond()
    {
        // Arrange: 'commit' name matches but '-m' is required and missing →
        // hard failure on the first branch must short-circuit and NOT try the
        // second branch.
        var commitParser = Parser.SubCommand(
            "commit",
            Parser.Map<CommitSettings>(
                (string m) => new CommitSettings(m),
                new Parser.Option<string>("message", "-m", "Msg").Required().Build()
            ),
            (s) => 1,
            "Commit"
        );

        var fallback = Parser.SubCommand(
            "commit",
            Parser.Map<CommitSettings>(
                (string m) => new CommitSettings(m),
                new Parser.Option<string>("message", "-m", "Msg").Build()
            ),
            (s) => 2,
            "Fallback"
        );

        var router = commitParser.Or(fallback);

        // Act
        var result = router.Parse(["commit"]);

        // Assert
        Assert.IsType<ParseFailure<Func<int>>>(result);
    }
}
