/*
The following program uses the parser library to define and parse simple
Git commands. Specifically git push <remote>, git commit -m <message> --amend,
including --verbose for both commands.
*/

using ParserLibrary;

namespace GitCommand;

public record struct PushSettings(string Remote);
public record struct CommitSettings(string Message, bool Amend);
public record struct GlobalSettings(bool Verbose);

public class Program
{
    private Parser<Func<int>> CreateParser()
    {
        // Define records for holding parsed settings of commands
        int RunPush(GlobalSettings globals, PushSettings settings) { return 0; }
        int RunCommit(GlobalSettings globals, CommitSettings settings) { return 0; }

        // Define parsers for individual commands by mapping parsed values to the records
        // Note this gives you the freedom to set up the given factory function.
        var pushParser = Parser.Map<PushSettings>(
          (string remote) => new PushSettings(remote),
          new Parser.PositionalArgument<string>("remote", "Remote to push to").Build()
        );
        var commitParser = Parser.Map<CommitSettings>(
          (string msg, bool amend) => new CommitSettings(msg, amend),
          new Parser.Option<string>("message", "-m", "Message describing the commit").Required().Build(),
          new Parser.Flag("amend", "-a", "Amend previous commit").AddAlias("--amend").Build()
        );

        // Pack the subcommands into an encompassing parser. Either the first, or the second command
        // is taken.
        var appParser = Parser
          .SubCommand<GlobalSettings, PushSettings>("push", pushParser, RunPush, "Pushes code to a remote")
          .Or(Parser.SubCommand<GlobalSettings, CommitSettings>("commit", commitParser, RunCommit, "Commits changes to the repo"));

        // Wrap the parser into global settings, which can be applied everywhere in the parsers it
        // contains - verbose in our case.
        return Parser.WithGlobals(
          appParser,
          Parser.Map<GlobalSettings>(
            (bool verbose) => new GlobalSettings(verbose),
            new Parser.Flag("verbosity", "-v", "How loud should I be?").Build()
          )
        );
    }

    public static void Main(string[] args)
    {
        var program = new Program();
        var parser = program.CreateParser();
        if (parser.ParseAndRun(args) != 0) // Note you may call only Parse() and handle the result yourself
        {
            Console.WriteLine("Parsing failed");
        }
        // ... continue curing cancer
    }
}