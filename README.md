# Parser

A command-line argument parser based on parser combinators. Our name is not innovative, our approach is!

## Content

- [Prerequisites](#prerequisites)
- [Project Structure](#project-structure)
- [Build](#build)
- [Run tests](#run-tests)
- [Description](#description)
- [Example Usage](#example-usage)
    - [Simple greet parser](#simple-greet-parser)
    - [Complex git command parser](#complex-git-command-parser)
- [Philosophy](#philosophy)
- [Limitations](#limitations)
- [API Description](#api-description)
    - [Settings](#settings)
    - [Primitive parsers](#primitive-parsers)
    - [Composition](#composition)
    - [Multicommand parsers](#multicommand-parsers)
    - [Global Command](#global-command)
    - [Running a Parser](#running-a-parser)
    - [Tokenization](#tokenization)
    - [Builder Pattern](#builder-pattern)
- [Extension Points](#extension-points)

## Prerequisites
- .NET 8.0 SDK or higher

## Project Structure
- `ParserLibrary/` - the parser library
- `ExampleProgram/` - example demonstrating library usage
- `NumactlExample/` - second example, a partial reimplementation of the `numactl(1)` CLI
- `ParserLibrary.InHouseTests/` - unit tests written by the team
- `ParserLibrary.Tests/` - external API tests integrated from `checkpoint/api-testing-s06`
- `ParserLibrary.TestsOther/` - external API tests integrated from `checkpoint/api-testing-s05`
- `build/` - output directory for the built library

## Build
To build everything from the repository root:

```
dotnet build --configuration Release
```

To run the `ExampleProgram`:

```
dotnet run --project ExampleProgram
```

## Run tests
All three test projects run from the repository root with a single command:

```
dotnet test --configuration Release
```

Or one project at a time, e.g.:

```
dotnet test ParserLibrary.InHouseTests --configuration Release
dotnet test ParserLibrary.Tests       --configuration Release
dotnet test ParserLibrary.TestsOther  --configuration Release
```

## Description

Parser is a fast and scalable command line arguments parser for C# applications fitted to a functional programming style. Based on the principles of [parser combinators](https://en.wikipedia.org/wiki/Parser_combinator), *Parser* excels at fast parsing and type safety.

## Example Usage

### Simple greet parser

```cs
using ParserLibrary;

// 1. Define your settings
public record GreetSettings(string Name, int Count, bool Uppercase);

// 2. Define callback
static int RunGreet(GreetSettings settings)
{
    var greeting = $"Hello, {settings.Name}!";
    if (settings.Uppercase) greeting = greeting.ToUpper();
    for (int i = 0; i < settings.Count; i++)
        Console.WriteLine(greeting);
    return 0;
}

// 3. Build primitive parsers
var nameParser = new Parser.PositionalArgument<string>("name", "Name to greet")
    .Required()
    .Build();

var countParser = new Parser.Option<int>("count", "Number of times to greet")
    .AddShortAlias("-n")
    .Default(1)
    .Build();

var uppercaseParser = new Parser.Flag("uppercase", "Print greeting in uppercase")
    .AddShortAlias("-u")
    .Build();

// 4. Compose into a settings parser
var greetParser = Parser.Map<GreetSettings>(
    (name, count, uppercase) => new GreetSettings(name, count, uppercase),
    nameParser,
    countParser,
    uppercaseParser
);

// 5. Parse and run
var result = greetParser.Parse(args);
return result switch
{
    ParseSuccess<GreetSettings> success => RunGreet(success.Value),
    ParseFailure<GreetSettings> failure => { Console.Error.WriteLine(failure.Error); return 1; },
    _ => 1
};
```

### Complex git command parser

See [example git command program](./ExampleProgram/src/Program.cs).

## Philosophy
- no attributes and minimal reflection: configuration is done via function composition, removing the need for runtime introspection
- immutable data: CLI states are represented by `record` classes, which are completely separate from the parsing logic
- no boilerplate: parsers bind directly to callbacks
- result-oriented: no clunky `try catch` - parsing does not throw exceptions. Parsing returns a discriminated union (`ParseSuccess`, `ParseFailure`, or `MatchFailure`).

## Limitations
- `Map()` does not verify at compile time that the number and types of parsers match the factory function — mismatches result in runtime errors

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
not be empty strings. If positional arguments begin with `-`, they must come after the delimiter.
By default, that's `--`. After the delimiter, they must be a space before
following positional arguments.
```cs
// Parser.Argument(string name, string description)
var projectPathParser = new Parser.Argument<string>("project_path", "Path to the .csproj file").Build();
```
2. *options*: either short, long, or both. The `name` is automatically registered as a long alias (`--name`). Short aliases can be added via `.AddShortAlias()` and additional long aliases via `.AddLongAlias()`. Short options must begin with `-`, followed by exactly one non `-` ASCII character. Long options begin with `--`, followed by one non `-` ASCII character and then by one or more ASCII characters. Names of options (defined in the constructor) are also considered a long option - in this case, preceding dashes are not passed. `-h` and `--help` are reserved and already predefined to display a help description - they must not be overwritten. A help description is also shown when the array of arguments is empty.
```cs
// Parser.Option(string name, string description)
var configurationParser = new Parser.Option<string>("configuration", "Build configuration").AddShortAlias("-c").Default("Debug").Build();

// Or equivalently, using the short alias constructor
// Parser.Option(string name, string shortAlias, string description)
var configurationParser = new Parser.Option<string>("configuration", "-c", "Build configuration").Default("Debug").Build();
```
3. *flags*: boolean switches. Their format is identical to an option.
```cs
var noCacheParser = new Parser.Flag("no-cache", "Disables build cache").Build();
```
The `.Build()` methods must be called to instantiate the parser. As seen in the example, primitive parsers can be assigned a default value using `.Default(T value)`. The complete list of builder methods can be seen in [Builder](#Builder pattern).

#### Edge cases
- if a parameter is defined more than once on the command line, it is not considered erroneous - only its first occurence is taken into account
- two options or flags in the same parser (bound together by `Map()`) cannot share the same switches, otherwise an exception is thrown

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

Note that combinators may be used not only for combining subcommand parsers, but for atomic parsers as well! For example,
you can use the `.Or()` combinator to implement mutual exclusion of options.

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
To parse CL arguments and run, you simply call `.Parse(string[] args)` with `args` (as you receive them from your `Main`) on your top level parser. Then you can call `Run()` on the returned result, which either invokes a callback function (in case a parser matches) or displays and error to the user.
```cs
ParseResult result = finalParser.Parse(args);
finalParser.Run(result);
```
The above-mentioned calls are combinations of two logically separated functions:
1. `.Parse()` parses command line arguments and returns `ParseResult<Func<int>>`, represented `ParseSuccess` or `ParseFailure`. `ParseFailure` contains an attribute `.Error`, specifying which parsing error, caused by user input,
has occured. You can see all of them in [here](./ParserLibrary/src/Errors.cs). If `MatchFailure` is returned, this
means a parser has failed to match to user input.
2. `.Run(Parser<Func<int>>)` accepts the parsed arguments (returned from `Parse()`) and either invokes defined callbacks (in the case of `ParseSuccess`), or displays a parsing error to the console and returns (in the case of `ParseFailure` or `MatchFailure`). It returns an application exit code.

Note you're allowed to only run `.Parse()` on your main parser and handle the result or failure yourself.

### Tokenization
*Parser* support chaining of flags: `rm -rf` is equal to `rm -r -f`. However, all other combinations of parameters must be separated with a space. Specifying values for options can be done with or without a space (`-v1` or `-v 1`).

### Builder Pattern
*Options*, *flags*, and *positional arguments* are defined by their constructors and any such object is instantly valid. However, additional behaviour can be stacked up using the following builder methods:
- `.AddDefault(T value)` or `Default(T value)`: sets the default value of an option or a parameter. Types must match.
- `.SetValidator(Func<T, ValidationError?> validator)`: Set a condition on the given value. For example, the validator predicate can define a range of accepted values.
- `.Required()`: makes an option or a parameter required. Flags cannot be required. 

## Extension Points
If you desire to extend the current functionality, you can do so in:
- `ParserExtensions`: a static class where you can define additional behaviour, such as speacial combinators (e.g. the current version does not support parsing multiple values for the same option. If needed, a self-defined `.Multiple` combinator is the expected solution.)
- `ParserPriority`: a non-primitive parser combines many parsers together. Although the library aims to be declarative, a weird behavior may arise when `.Map()` maps parser in a certain order (e.g. if positional arguments are put in front of option, its parsers "eat-up" all options). The default [parser priority](./ParserLibrary/src/ParserPriority.cs) is to parse positional arguments last. However, you may define you own.




