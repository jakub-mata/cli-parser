using ParserLibrary;
using Xunit;

namespace ParserLibrary.Tests;

// Note: AI was used for help with method naming and discussion about coverage of tests.

// Probably you have just forgot to update the README
// .Default() is missing from the builder, and .Validator()
// is actually named .SetValidator() unlike what the README suggests.

public class TypeValidationTests
{
    [Fact]
    public void Setting_ValidatorPredicatePasses_ReturnsSuccess()
    {
        // Arrange
        var parser = Parser.Map<int>(
            (int x) => x,
            new Parser.Option<int>("count", "Count")
                .SetValidator(v => v > 0 ? null : new ValidationError("Number is not positive."))
                .Build()
        );

        // Act
        var result = parser.Parse(["--count", "5"]);

        // Assert
        Assert.IsType<ParseSuccess<int>>(result);
    }

    [Fact]
    public void Setting_ValidatorPredicateFails_ReturnsParseFailure()
    {
        // Arrange
        var errorMsg = "Not greater than 100";
        var parser = Parser.Map<int>(
            (int x) => x,
            new Parser.Option<int>("count", "Count")
                .SetValidator(v => v > 100 ? null : new ValidationError(errorMsg))
                .Build()
        );

        // Act
        var result = parser.Parse(["--count", "50"]);

        // Assert
        var failure = Assert.IsType<ParseFailure<int>>(result);
        var error = Assert.IsType<ValidationError>(failure.Error);
        Assert.Equal(errorMsg, error.Message);
    }

    [Theory]
    [InlineData(0, 1, 10)]
    [InlineData(11, 1, 10)]
    [InlineData(-1, 0, 100)]
    public void Setting_ValidatorWithBoundedInt_RejectsOutOfRangeValue(int value, int min, int max)
    {
        // Arrange
        var errMsg = "Not within range";
        var parser = Parser.Map<int>(
            (int count) => count,
            new Parser.Option<int>("count", "-n", "Count")
                .SetValidator(v => (v >= min && v <= max) ? null : new ValidationError(errMsg))
                .Build()
        );

        // Act
        var result = parser.Parse(["-n", value.ToString()]);

        // Assert
        var failure = Assert.IsType<ParseFailure<int>>(result);
        var error = Assert.IsType<ValidationError>(failure.Error);
        Assert.Equal(errMsg, error.Message);
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("false", false)]
    public void TypeConversion_ValidBooleanString_ReturnsBool(string input, bool expected)
    {
        // Arrange
        var parser = Parser.Map<bool>(
            (bool flag) => flag,
            new Parser.Option<bool>("flag", "-f", "Boolean flag").Build()
        );

        // Act
        var result = parser.Parse(["-f", input]);

        // Assert
        var success = Assert.IsType<ParseSuccess<bool>>(result);
        Assert.Equal(expected, success.Value);
    }

    [Theory]
    [InlineData("not-a-bool")]
    [InlineData("123")]
    [InlineData("")]
    public void TypeConversion_InvalidBooleanString_ReturnsParseFailure(string input)
    {
        // Arrange
        var parser = Parser.Map<bool>(
            (bool b) => b,
            new Parser.Option<bool>("flag", "-f", "Boolean flag").Build()
        );

        // Act
        var result = parser.Parse(["-f", input]);

        // Assert
        var failure = Assert.IsType<ParseFailure<bool>>(result);
        Assert.IsType<TypeCastError>(failure.Error);
    }

    [Theory]
    [InlineData("1", 1)]
    [InlineData("0", 0)]
    [InlineData("-5", -5)]
    [InlineData("100", 100)]
    public void TypeConversion_ValidIntegerString_ReturnsInt(string input, int expected)
    {
        // Arrange
        var parser = Parser.Map<int>(
            (int count) => count,
            new Parser.Option<int>("count", "-c", "Count").Build()
        );

        // Act
        var result = parser.Parse(["-c", input]);

        // Assert
        var success = Assert.IsType<ParseSuccess<int>>(result);
        Assert.Equal(expected, success.Value);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("1.5")]
    [InlineData("")]
    [InlineData("1e10")]
    public void TypeConversion_InvalidTypeString_ReturnsParseFailure(string input)
    {
        // Arrange
        var parser = Parser.Map<int>(
            (int count) => count,
            new Parser.Option<int>("count", "-c", "Count").Build()
        );

        // Act
        var result = parser.Parse(["-c", input]);

        // Assert
        var failure = Assert.IsType<ParseFailure<int>>(result);
        Assert.IsType<TypeCastError>(failure.Error);
    }

    [Theory]
    [InlineData("json")]
    [InlineData("xml")]
    [InlineData("csv")]
    public void DomainValidation_ValueInsideFixedSet_ReturnsSuccess(string input)
    {
        // Arrange
        var allowedFormats = new[] { "json", "xml", "csv" };

        var parser = Parser.Map<string>(
            (string format) => format,
            new Parser.Option<string>("format", "-f", "Output format")
                .SetValidator(v =>
                    allowedFormats.Contains(v) ? null : new ValidationError("Not an allowed format")
                )
                .Build()
        );

        // Act
        var result = parser.Parse(["-f", input]);

        // Assert
        Assert.IsType<ParseSuccess<string>>(result);
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("JSON")]
    [InlineData("")]
    public void DomainValidation_ValueOutsideFixedSet_ReturnsParseFailure(string input)
    {
        // Arrange
        var allowedFormats = new[] { "json", "xml", "csv" };
        var errMsg = "Not an allowed format";

        var parser = Parser.Map<string>(
            (string format) => format,
            new Parser.Option<string>("format", "-f", "Output format")
                .SetValidator(v => allowedFormats.Contains(v) ? null : new ValidationError(errMsg))
                .Build()
        );

        // Act
        var result = parser.Parse(["-f", input]);

        // Assert
        var failure = Assert.IsType<ParseFailure<string>>(result);
        var error = Assert.IsType<ValidationError>(failure.Error);
        Assert.Equal(errMsg, error.Message);
    }
}
