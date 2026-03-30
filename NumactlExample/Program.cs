using ParserLibrary;
using System.Linq.Expressions;


namespace NumactlExample
{
    public record struct NumactlSettings(
        bool hardware, 
        bool show, 
        string[] membind, 
        string[] interleave, 
        string[] physcpubind, 
        string preferred, 
        string command, 
        string[] commandArgs
    );
    internal class Program
    {
        public static Parser<NumactlSettings> CreateParser()
        {
            return Parser.Map<NumactlSettings>(
                (bool hardware, bool show, string[] membind, string[] interleave, string[] physcpubind, string preferred, string command, string[] commandArgs) => new NumactlSettings(hardware, show, membind, interleave, physcpubind, preferred, command, commandArgs),
                    new Parser.Flag("hardware", "-H", "Show inventory of available nodes on the system.").AddAlias("--hardware").Build(),
                    new Parser.Flag("show", "-s", "Show NUMA policy settings of the current process.").AddAlias("--show").Build(),
                    new Parser.Option<string[]>("membind", "-m", "Only allocate memory from nodes. Allocation will fail when there is not enough memory available on these nodes. nodes may be specified as noted above.").SetMultipleValues(Parser.Option<string[]>.LIMITLESS).AddAlias("--membind").Build(),
                    new Parser.Option<string[]>("interleave", "-i", "Set a memory interleave policy.Memory will be allocated using round robin on nodes. When memory cannot be allocated on the current interleave target fall back to other nodes.Multiple nodes may be specified on --interleave, --membind and--cpunodebind.You may specify \"all\", which means all nodes in the current cpuset.nodes may be specified as N,N,N or N - N or N, N-N or N-N,N - N and so forth.Relative nodes may be specifed as + N,N,N or +N - N or + N,N - N and so forth.The + indicates that the node numbers are relative to the process' set of allowed nodes in its current cpuset. A !N-N notation indicates the inverse of N-N, in other words all nodes except N-N. If used with + notation, specify !+N-N.").SetMultipleValues(Parser.Option<string[]>.LIMITLESS).AddAlias("--interleave").Build(),
                    new Parser.Option<string[]>("physcpubind", "-C", "Only execute process on cpus. This accepts cpu numbers as shown in the processor fields of /proc/cpuinfo, or relative cpus as in relative to the current cpuset. You may specify \"all\", which means all cpus in the current cpuset. Physical cpus may be specified as N,N,N or N-N or N,N-N or N-N,N-N and so forth. Relative cpus may be specifed as +N,N,N or +N-N or +N,N-N and so forth. The + indicates that the cpu numbers are relative to the process' set of allowed cpus in its current cpuset. A !N-N notation indicates the inverse of N-N, in other words all cpus except N-N. If used with + notation, specify !+N-N.").SetMultipleValues(Parser.Option<string[]>.LIMITLESS).AddAlias("--physcpubind").Build(),
                    new Parser.Option<string>("preferred", "-p", "Preferably allocate memory on node, but if memory cannot be allocated there fall back to other nodes. This option takes only a single node number. Relative notation may be used.").AddAlias("--preffered").Build(),
                    new Parser.PositionalArgument<string>("command", "Command to be executed").Required().Build(),
                    new Parser.PositionalArgument<string[]>("arguments", "Arguments to be used in the command").Build()

                );

        }
        private static bool IsNullOrEmpty(string[] arr)
        {
            return arr is not null && arr.Length > 0;
        }
        public static int RunTime(NumactlSettings settings)
        {
            if (settings.hardware)
            {
                System.Console.WriteLine("MOCK: Printing the hardware configuration");
            } else if (settings.show)
            {
                System.Console.WriteLine("MOCK: Printing the current configuration");
            } else
            {
                System.Console.WriteLine("MOCK: Printing the command that would run");
                System.Console.WriteLine("MOCK: Command: " + settings.command);
                System.Console.WriteLine("MOCK: Command args: " + settings.commandArgs);
                System.Console.WriteLine("MOCK: Printing the configuration");
                if (IsNullOrEmpty(settings.membind))
                {
                    System.Console.WriteLine("MOCK: Membind: " + settings.membind);
                }
                if (IsNullOrEmpty(settings.physcpubind))
                {
                    System.Console.WriteLine("MOCK: physcpubind: " + settings.physcpubind);
                }
                if (IsNullOrEmpty(settings.interleave))
                {
                    System.Console.WriteLine("MOCK: interleave: " + settings.interleave);
                }
                if (string.IsNullOrEmpty(settings.preferred))
                {
                    System.Console.WriteLine("MOCK: preferred: " + settings.preferred);
                }
            }

                return 0;
        }
        private static int HandleErrors(ParseFailure<NumactlSettings> failure)
        {
            // Implicit --help is handled automatically by the library, 
            // so we just print actual parsing errors here.
            foreach (var error in failure.Errors)
            {
                Console.WriteLine($"time: {error.Message}");
            }
            Console.WriteLine("Try 'time --help' for more information.");
            return 1;
        }
        static int Main(string[] args)
        {
            var parser = CreateParser();
            if (args.Length == 0) {
                Parser.PrintHelp(parser);
            }

            // Execute and Pattern Match (no subcommands needed)
            return parser.Parse(args) switch
            {
                ParseSuccess<NumactlSettings> success => RunTime(success.Value),
                ParseFailure<NumactlSettings> failure => HandleErrors(failure),
                _ => throw new Exception("Unknown return type")
            };
        }
    }
}
