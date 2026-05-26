using ParserLibrary;

namespace DateTimeConverter
{
    // example CLi input
    // -d 2026-05-25 -f dd.MM.

    public record struct DateTimeSettings(
        DateTime? dateTime,
        string? format // working with the C# native syntax dd MM yyyy
    );

    internal class Program
    {
        public static Parser<DateTimeSettings> CreateParser()
        {
            return Parser.Map<DateTimeSettings>(
                (
                    DateTime? dateTime,
                    string? format
                ) =>
                    new DateTimeSettings(
                       dateTime
                       , format
                    ),
                ParserExtensions.DateTimeOption("date", "-d", "Specify the date."),

                new Parser.Option<string>("format", "-f", "Specify the output format.").Build()
            );
        }

        static int Main(string[] args)
        {
            var parser = CreateParser();

            return parser.Parse(args) switch
            {
                ParseSuccess<DateTimeSettings> success => ProcessDateTime(
                    success.Value
                ),
                ParseFailure<DateTimeSettings> failure => HandleErrors(failure),
                _ => throw new Exception("Unknown return type"),
            };
        }

        static int ProcessDateTime(DateTimeSettings result)
        {
            if (result.dateTime.HasValue)
            {
                string formatString = result.format ?? "dd.MM.yyyy";

                Console.WriteLine(result.dateTime.Value.ToString(formatString));
            }
            else
            {
                Console.WriteLine("No date given on input.");
            }
            return 0;
        }

        private static int HandleErrors(ParseFailure<DateTimeSettings> failure)
        {
            Console.WriteLine($"DateTimeConverter: {failure.Error.Message}");
            return 1;
        }
    }
}
