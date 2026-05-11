using ParserLibrary;
using Xunit;

namespace ParserLibrary.Tests;

public class SettingsTests
{
    [Fact]
    public void SetValidator_FluentApi_Works()
    {
        var opt = new Parser.Option<int>("config", "desc");
        var result = opt.SetValidator(x =>
            x > 0 ? null : new ValidationError("config must be > 0")
        );

        Assert.Same(opt, result);

        var built = opt.Build();
        Assert.IsType<Parser<int>>(built);
    }

    [Fact]
    public void SetValidator_FiltersInvalidValues()
    {
        var opt = new Parser.Option<int>("num", "desc").SetValidator(x =>
            x > 0 ? null : new ValidationError("num must be > 0")
        );
        var parser = Parser.Map<int>((int _) => 1, opt.Build());

        var invalid = parser.Parse(new[] { "--num", "-1" });
        var valid = parser.Parse(new[] { "--num", "5" });

        var fail = Assert.IsType<ParseFailure<int>>(invalid);
        var success = Assert.IsType<ParseSuccess<int>>(valid);

        Assert.Equal(1, success.Value);
        Assert.NotNull(fail.Error);

        Assert.IsType<ValidationError>(fail.Error);
        Assert.Contains("num", fail.Error.Message, StringComparison.OrdinalIgnoreCase);
    }
}
