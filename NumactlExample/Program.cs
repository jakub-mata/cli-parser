namespace NumactlExample;

using System;
using System.Text.RegularExpressions;
using ParserLibrary;

public record struct NumactlSettings(
    bool Show,
    bool Hardware,
    string? Membind,
    string? Preferred,
    string? Interleave,
    string? Physcpubind,
    string? Command,
    string[]? CommandArgs
);

public class Program
{
    public static int RunNumactl(NumactlSettings settings, string[] args)
    {
        if (args.Length > 0)
        {
            settings.CommandArgs = args;
        }
        if (settings.Hardware)
        {
            Console.WriteLine("available: 2 nodes (0-1)");
            Console.WriteLine("node 0 cpus: 0 2 4 6 8 10 12 14 16 18 20 22");
            // ... truncated
            return 0;
        }

        if (settings.Show)
        {
            Console.WriteLine("policy: default");
            Console.WriteLine("preferred node: current");
            // ... truncated
            return 0;
        }

        Console.WriteLine($"will run {settings.Command}");

        if (settings.CommandArgs != null && settings.CommandArgs.Length > 0)
        {
            Console.WriteLine($"with args: {string.Join(" ", settings.CommandArgs)}");
        }

        if (!string.IsNullOrEmpty(settings.Physcpubind))
            Console.WriteLine($"CPU node bind: {settings.Physcpubind}");
        if (!string.IsNullOrEmpty(settings.Membind))
            Console.WriteLine($"membind: {settings.Membind}");
        if (!string.IsNullOrEmpty(settings.Preferred))
            Console.WriteLine($"preferred: {settings.Preferred}");
        if (!string.IsNullOrEmpty(settings.Interleave))
            Console.WriteLine($"interleave: {settings.Interleave}");

        return 0;
    }

    private static ValidationError? IsValidNodeList(string? input)
    {
        if (string.IsNullOrEmpty(input))
            return null;

        if (input.Equals("all", StringComparison.OrdinalIgnoreCase))
            return null;

        if (Regex.IsMatch(input, @"^(\d+(-\d+)?)(,\d+(-\d+)?)*$"))
            return null;

        return new ValidationError("Invalid format.");
    }

    public static Parser<NumactlSettings> CreateParser()
    {
        // Defining primitive parsers
        var showOpt = new Parser.Flag("show", "-s", "Show current NUMA policy.")
            .AddLongAlias("--show")
            .Build();

        var hwOpt = new Parser.Flag("hardware", "-H", "Print hardware configuration.")
            .AddLongAlias("--hardware")
            .Build();

        var memOpt = new Parser.Option<string>(
            "membind",
            "-m",
            "Allocate memory from given nodes only."
        )
            .AddLongAlias("--membind")
            .SetValidator(IsValidNodeList)
            .Build();

        var prefOpt = new Parser.Option<string>(
            "preferred",
            "-p",
            "Prefer memory allocations from given node."
        )
            .AddLongAlias("--preferred")
            .SetValidator(IsValidNodeList)
            .Build();

        var intOpt = new Parser.Option<string>(
            "interleave",
            "-i",
            "Interleave memory allocation across given nodes."
        )
            .AddLongAlias("--interleave")
            .SetValidator(IsValidNodeList)
            .Build();

        var physOpt = new Parser.Option<string>("physcpubind", "-C", "Run on given CPUs only.")
            .AddLongAlias("--physcpubind")
            .SetValidator(IsValidNodeList)
            .Build();

        var cmdArg = new Parser.PositionalArgument<string>("command", "Command to run.")
            .Required()
            .Build();

        // Defining info parser, this accepts only the flags for showing info (show, hardware) and fails if any command is provided.
        var infoParser = Parser.Map<NumactlSettings>(
            (bool show, bool hw) =>
                new NumactlSettings(show, hw, null, null, null, null, null, null),
            showOpt,
            hwOpt
        );

        // Defining execution Parsers. Each parser represents an exclusive parsing path (mutually exclusive)
        // Path A: Command + Membind (-m)
        var execMem = Parser.Map<NumactlSettings>(
            (string mem, string phys, string cmd) =>
                new NumactlSettings(false, false, mem, null, null, phys, cmd, null),
            memOpt,
            physOpt,
            cmdArg
        );

        // Path B: Command + Preferred (-p)
        var execPref = Parser.Map<NumactlSettings>(
            (string pref, string phys, string cmd) =>
                new NumactlSettings(false, false, null, pref, null, phys, cmd, null),
            prefOpt,
            physOpt,
            cmdArg
        );

        // Path C: Command + Interleave (-i)
        var execInt = Parser.Map<NumactlSettings>(
            (string inter, string phys, string cmd) =>
                new NumactlSettings(false, false, null, null, inter, phys, cmd, null),
            intOpt,
            physOpt,
            cmdArg
        );

        // Path D: Command without any memory policy
        var execNone = Parser.Map<NumactlSettings>(
            (string phys, string cmd) =>
                new NumactlSettings(false, false, null, null, null, phys, cmd, null),
            physOpt,
            cmdArg
        );

        // Final combination using the .Or() combinator
        // The code evaluates parsers top to bottom. If the user provides a command, infoParser fails
        // and the next one is tried. If the user provides both "-m" and "-p", all exec parsers
        // will fail because none of them are mapped to accept both simultaneously.
        return infoParser.Or(execMem).Or(execPref).Or(execInt).Or(execNone);
    }

    public static int Main(string[] args)
    {
        var parser = CreateParser();

        if (args.Length == 0)
        {
            Parser.PrintHelp(parser);
            return 0;
        }

        return parser.Parse(args) switch
        {
            ParseSuccess<NumactlSettings> success => RunNumactl(
                success.Value,
                success.GetRemainingArgs()
            ),
            ParseFailure<NumactlSettings> failure => HandleErrors(failure),
            _ => throw new Exception("Unknown return type"),
        };
    }

    private static int HandleErrors(ParseFailure<NumactlSettings> failure)
    {
        Console.WriteLine($"numactl: {failure.Error.Message}");
        Console.WriteLine("Try 'numactl --help' for more information.");
        return 1;
    }
}
