# Parser

A command-line argument parser based on parser combinators. Our name is not innovative, our approach is!

## Prerequisites
- .NET 8.0 SDK or higher

## Project Structure
- `ParserLibrary/` - The parser library
- `ExampleProgram/` - Example demonstrating library usage

## Build
To build these programs, run:

```
dotnet build
```

And to run the `ExampleProgram`, run:

```
dotnet run --project ExampleProgram
```

## Description

Parser is a fast and scalable command line arguments parser for C# applications fitted to a functional programming style. Based on the principles of [parser combinators](https://en.wikipedia.org/wiki/Parser_combinator), *Parser* excells at fast parsing and type safety.


## Example Usage

See [example git command program](./ExampleProgram/src/Program.cs).

## Philosophy
- no attributes and minimal reflection: configuration is done via function composition, removing the need for runtime introspection
- immutable data: CLI states are represented by `record` classes, which are completely separate from the parsing logic
- no boilerplate: parsers bind directly to callbacks
- result-oriented: no clunky `try catch` - parsing does not throw exceptions. Parsing returns a discriminated union (`ParseSuccess` or `ParseFailure`)

## API Description
As mentioned above, *Parser* is inspired by parser combinators. These are higher-order functions accepting parsers as parameters and returning a parser as an output. You build your CLI by stacking parsers on top of each other, sort of like Legos.


### Settings
Before you build the parser itself, you should declare your settings first. Settings are `records` holding parsed data relating to a certain command or the global state. In other words, each command has a set of arguments, options, and flags whose values are represented by these settings.
```cs
public record BuildSettings(string projectPath, string configuration, bool noCache)

int RunBuild(BuildSettings settings)
{
    // Curing cancer...
    return 0;
}
```
As you can see, you also define the function to be executed when a given command is parsed. This callback then receives these settings as a paramater. The function must return an `int` that represents an exit code.

### Primitive parsers

Each of your options must have a primitive parser specifying its meaning and usage. *Parser* allows you to create 3 types of settings:
1. *positional arguments*: they are parsed in the order they are defined. Both `name` and `description` must
not be empty strings. If positional arguments begin with `-`, they must come after the delimeter.
By default, that's `--`, but it can be set with `Parser.Delimeter = <your-delimeter>`. Note only non-whitespace ASCII,
characters, which are not letters or numbers, are allowed. After the delimeter, they must be a space before
following positional arguments.
```cs
// Parser.Argument(string name, string description)
var projectPathParser = new Parser.Argument<string>("project_path", "Path to the .csproj file").Build();
```
2. *options*: either short, long, or both. Strings for short options must begin with `-`, followed by exactly one non `-` ASCII character. Long options begin with `--`, followed by one non `-` ASCII character and then by one or more ASCII characters. `-h` and `--help` are reserved and already predefined to display a help description - they must not be overwritten. A help description is also shown when the array of arguments is empty.
```cs
// Parser.Option(string name, string alias, string description)
var configurationParser = new Parser.Option<string>("configuration", "--config", "Build configuration").AddAlias("-c").Default("Debug").Build(); // string means the provided value is cast to a string
```
3. *flags*: boolean switches. Their format is identical to an option.
```cs
var noCacheParser = new Parser.Flag("cache", "--no-cache", "Disables build cache").Build();
```
The `.Build()` methods must be called to instantiate the parser. As seen in the example, primitive parsers can be assigned a default value using `.Default(T value)`. The complete list of builder methods can be seen in [Builder](#Builder pattern).

#### Edge cases
- if a parameter is defined more than once on the command line, it is not considered erroneous - only its first occurence is taken into account
- two options or flags cannot share the same switches, otherwise an exception is thrown

### Composition
To build the final parser, you compose individual (primitive) parser together using the `Map()` method, which returns a `Parser<T>` class (e.g. `Parser<BuildSettings>`) representing the parser. It takes in a factory function for `Settings`, followed by the exact amount of parsers needed to satisfy the function. Notice that the factory function allows you to explicitely specify how to marshall parsed values and use them to instantiate your `Setting`. Values
provided into the factory function are cast to types provided in the settings.
```cs
var buildArgsParser = Parser.Map(
    (path, config, noCache) => new BuildSettings(path, config, noCache),
    projectPathParser,
    configurationParser,
    noCacheParser
);
```
This type of parser could be all you need if all you desire is calling a program with one command, some options and arguments. However, you might find the need to extend the command for additional subcommands...

### Multicommand parsers
To clarify, a root command could be `git`, while `push` or `pull` are its subcommands with their respective parameters. Naturally, you can recursively extend subcommands for more subcommands (e.g. git remote add)! For this purpose, *Parser* offers
- `.SubCommand<Settings>(string name, Parser<Settings> argsParser, Func<Settings, int> handler)`: consumes the name of the subcommand and binds parsed data to the callback handler. Returns a ready-to-be-run `Parser<Func<int>>`.
- `.SubCommand<GlobalSettings, Settings>(string name, Parser<T> argsParser, Func<GlobalSettings, Settings, int> handler)`: for when the command accepts global settings as well.
- `Or<T>(this Parser<T> first, Parser<T> second)`: returns `Parser<T>`, a union of two parsers.

```cs
var buildParser = Parser
    .Subcommand<BuildSettings>("build", buildArgsParser, RunBuild)
    .Or(Parser.Subcommand<TestSettings>("test", testArgsParser, RunTest))
    .Or(Parser.Subcommand<PublishSettings>("publish", publishArgsParser, RunPublish))
```

### Global Command
Defining global level parameters is almost identical to defining commands. You start by defining a `record` to hold the parameters, then define its parser.
```cs
public record GlobalSettings(bool Verbose, string filename);
var globalParser = Parser.Map(
    (verbose, filename) => new GlobalSettings(verbose, filename),
    Parser.Flag("-v", "Verbose mode"),
    Parser.Argument("filename", "Config file")
);
```
Finally, you wrap the subcommands parser into this global parser.
```cs
var finalParser = parser.WithGlobals(buildParser, globalParser);
```
Of course, you do not have to have any global parameters and just use `parser`.

It is important to note that if you use global settings, your callbacks (`RunBuild` in our case), must
accept the global settings as the 1st param and its own as 2nd (`int RunBuild(GlobalSettings gs, BuildSettings bs)`).

### Running a Parser
To parse CL arguments and run, you simply call `.ParseAndRun(string[] args)` with `args` (as you receive them from your `Main`) on your top level parser.
```cs
int code = finalParser.ParseAndRun(args); // returns an exit code
```
The `.ParseAndRun(string[] args)` method is a shorthand for invoking two methods:
1. `.Parse()` parses command line arguments and returns `ParseResult<Func<int>>`, represented by either `ParseSuccess` or `ParseFailure`. `ParseFailure` contains an attribute `.Errors`, which is a list of `Error` types. You can see
all of them in [here](./ParserLibrary/src/Errors.cs).
2. `.Run(Parser<Func<int>>)` accepts the parsed arguments (returned from `Parse()`) and either invokes defined callbacks (in the case of `ParseSuccess`), or displays a parsing error to the console and returns (in the case of `ParseFailure`). It returns an application exit code.

Note you're allowed to only run `.Parse()` on your main parser and handle the result or failure yourself.

### Tokenization
*Parser* support chaining of flags: `rm -rf` is equal to `rm -r -f`. However, all other combinations of parameters must be separated with a space. Specifying values for options can be done with or without a space (`-v1` or `-v 1`).

### Builder Pattern
*Options*, *flags*, and *positional arguments* are defined by their constructors. However, additional behaviour can be stacked up using the following builder methods:
- `.Default(T value)`: sets the default value of an option or a parameter. Types must match.
- `.Filter(Predicate<T> filter)`: Set a condition on the given value. For example, the filter predicate can
define a range of accepted values.
- `.Required()`: makes an option or a parameter required. Flags cannot be required. 
- `.MultipleValues(uint amount)`: specific to options, allows various values to be passed after the option is
specified. For example, to accept a range of ports, you can define `--port 20 80` with `.MultipleValues(2)`.
All passed values must have the same type. The exact `amount` of values must be passed, unless you use a 
special predefined constant `UNLIMITED`. Then, any amount can be passed, up until the input ends.
- `.Serialize(Func<in string, out T>)`: `Parser` will handle parsing of primitive types for you. Should you
wish an option or parameter to have a non-primitive type, you can serialize the passed string value yourself.