using System.Globalization;
using ParserLibrary;

namespace DateConverter;

public record struct DateTimeSettings(DateTime Date, string TimeFormat);

internal static class Program
{
    private static readonly Dictionary<string, string> TokenMap = new()
    {
        { "%d", "dd" },
        { "%m", "MM" },
        { "%Y", "yyyy" },
        { "%H", "HH" },
        { "%M", "mm" },
    };

    private static string ConvertFormat(string userFormat)
    {
        string csharpFormat = userFormat;

        foreach (var token in TokenMap)
        {
            csharpFormat = csharpFormat.Replace(token.Key, token.Value);
        }

        return csharpFormat;
    }

    private static Parser<DateTimeSettings> CreateParser()
    {
        return Parser.Map<DateTimeSettings>(
            (DateTime date, string format) => new DateTimeSettings(date, ConvertFormat(format)),
            new Parser.Option<DateTime>(
                "date",
                "-d",
                "Date to convert in ISO format (YYYY-MM-DDThh:mm:ss)"
            ).Build(),
            new Parser.Option<string>(
                "format",
                "-f",
                "Format in unix/regex tokens, e.g., --format=%d.%m."
            ).Build()
        );
    }

    private static int RunTime(DateTimeSettings settings, string[]? remainingArgs)
    {
        Console.WriteLine(settings.Date.ToString(settings.TimeFormat));
        return 0;
    }

    private static int HandleErrors(ParseFailure<DateTimeSettings> failure)
    {
        Console.WriteLine($"DateConverter: {failure.Error.Message}");
        Console.WriteLine("Try 'DateConverter --help' for more information.");
        return 1;
    }

    public static int Main(string[] args)
    {
        var parser = CreateParser();

        return parser.Parse(args) switch
        {
            ParseSuccess<DateTimeSettings> success => RunTime(
                success.Value,
                success.GetRemainingArgs()
            ),
            ParseFailure<DateTimeSettings> failure => HandleErrors(failure),
            _ => throw new Exception("Unknown return type"),
        };
    }
}
