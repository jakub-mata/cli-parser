using ParserLibrary;

namespace GnuTime;

// The record holding settings of the time command
public record struct TimeSettings(
    string? Format,
    bool Portability,
    string? Output,
    bool Append,
    bool Verbose,
    bool Version,
    string? Command,
    string[]? CommandArgs
);

public class Program
{
    // Callback for when the time command is parsed
    public static int RunTime(TimeSettings settings, string[]? args)
    {
        if (args == null)
        {
            settings.CommandArgs = args;
        }
        // Handle standard exit flags
        if (settings.Version)
        {
            Console.WriteLine("GNU time 1.9 (Parser Mock Edition)");
            return 0;
        }

        Console.WriteLine("=== MOCK TIME EXECUTION ===");

        // Positional arguments
        Console.WriteLine($"Target Command : {settings.Command}");
        if (settings.CommandArgs != null && settings.CommandArgs.Length > 0)
        {
            Console.WriteLine($"Target Args    : {string.Join(" ", settings.CommandArgs)}");
        }

        // Flags
        if (settings.Verbose)
            Console.WriteLine("[Verbose]      : Gathering extreme detail about the program...");

        if (settings.Portability)
            Console.WriteLine("[Formatting]   : Enforcing POSIX portable output format.");
        else if (!string.IsNullOrEmpty(settings.Format))
            Console.WriteLine(
                $"[Formatting]   : Applying custom format string -> '{settings.Format}'"
            );
        else
            Console.WriteLine("[Formatting]   : Using default TIME environment format.");

        if (!string.IsNullOrEmpty(settings.Output))
        {
            string mode = settings.Append ? "APPENDING to" : "OVERWRITING";
            Console.WriteLine($"[Output]       : {mode} file -> {settings.Output}");
        }
        else
        {
            Console.WriteLine("[Output]       : Sending timing results to stderr.");
        }

        Console.WriteLine("===========================");
        return 0;
    }

    // Configuration
    public static Parser<TimeSettings> CreateParser()
    {
        return Parser.Map<TimeSettings>(
            // The factory delegate that binds parsed values to our record
            (
                string format,
                bool portability,
                string output,
                bool append,
                bool verbose,
                bool version,
                string command
            ) =>
                new TimeSettings(
                    format,
                    portability,
                    output,
                    append,
                    verbose,
                    version,
                    command,
                    null
                ),
            // Options (require values)
            new Parser.Option<string>(
                "format",
                "-f",
                "Specify output format, overriding the TIME environment variable."
            ).Build(),
            new Parser.Flag("portability", "-p", "Use the portable output format.").Build(),
            new Parser.Option<string>(
                "output",
                "-o",
                "Do not send the results to stderr, but overwrite the specified file."
            ).Build(),
            // Flags (Boolean switches)
            new Parser.Flag(
                "append",
                "-a",
                "Do not overwrite but append (used together with -o)."
            ).Build(),
            new Parser.Flag(
                "verbose",
                "-v",
                "Give very verbose output about all the program knows about."
            ).Build(),
            new Parser.Flag(
                "version",
                "-V",
                "Print version information on standard output, then exit successfully."
            ).Build(),
            // Positional Arguments
            new Parser.PositionalArgument<string>("command", "The command to be timed.")
                .Required()
                .Build()
        );
    }

    public static int Main(string[] args)
    {
        var parser = CreateParser();

        // Execute and Pattern Match (no subcommands needed)
        return parser.Parse(args) switch
        {
            ParseSuccess<TimeSettings> success => RunTime(
                success.Value,
                success.GetRemainingArgs()
            ),
            ParseFailure<TimeSettings> failure => HandleErrors(failure),
            _ => throw new Exception("Unknown return type"),
        };
    }

    private static int HandleErrors(ParseFailure<TimeSettings> failure)
    {
        // Implicit --help is handled automatically by the library,
        // so we just print actual parsing errors here.
        Console.WriteLine($"time: {failure.Error.Message}");
        Console.WriteLine("Try 'time --help' for more information.");
        return 1;
    }
}
