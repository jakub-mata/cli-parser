# Sparky

Sparky is a fast and scalable command line arguments parser for C# applications fitted to a functional programming style. Based on the principles of [parser combinators](https://en.wikipedia.org/wiki/Parser_combinator), *Sparky* excells at fast parsing and type safety.


## Example Usage
A simple parser for *git* commands can be set up in the following way:

First, we define data classes for *push* and *commit* subcommands settings.
```cs
// Define settings for commands as simple data classes
public record PushSettings(string Remote, string Branch);
public record CommitSettings(string Message, bool Amend);
```
Next, we map command line arguments to these settings.
```cs
// Define the *push* subcommand by **mapping** a factory function
// to a parameter
var pushParser = Sparky.Map(
            (remote, branch) => new PushSettings(remote, branch),
            Sparky.Argument("remote", "Remote to push to"),
            Sparky.Argument("branch", "Branch to push")
        );
// Define the *commit* subcommand
var commitParser = Sparky.Map(
            (msg, amend) => new CommitSettings(msg, amend),
            Sparky.Option("-m", "Commit message").Default(""),
            Sparky.Flag("--amend", "Amend previous commit")
        );
```
Lastly, we package the subcommands into an encompassing parser.
```cs
// Pack the subcommands into an encompassing parser
var appParser = Sparky
            .Subcommand("push", pushParser, RunPush, "Pushes code to a remote")
            .Or(Sparky.Subcommand("commit", commitParser, RunCommit, "Commits changes to the repo"));

return appParser.ParseAndRun(args)
```
If parsing is successful, corresponding callbacks (either `RunPush` or `RunCommit`) are invoked. Otherwise, a help message is shown.

## Philosophy
- no reflection or attributes: configuration is done via function composition, removing the need for runtime introspection
- immutable data: CLI states are represented by `record` classes, which are completely separate from the parsing logic
- no boilerplate: parsers bind directly to callbacks
- result-oriented: no clunky `try catch` - parsing does not throw exceptions. Parsing returns a discriminated union (`ParseSuccess` or `ParseFailure`)

## API Description
As mentioned above, *Sparky* is inspired by parser combinators. These are higher-order functions accepting parsers as parameters and returning a parser as an output. You build your CLI by stacking parsers on top of each other, sort of like Legos.


### Settings
Before you build the parser itself, you should declare your settings first. Settings are `records` holding parsed data relating to a certain command. In other words, each command has a set of arguments, options, and flags whose values are represented by these settings. Only primitive data types are allowed.
```cs
public record BuildSettings(string projectPath, string configuration, bool noCache)

int RunBuild(BuildSettings settings)
{
    // Executing...
    return 0;
}
```
As you can see, you also define the function to be executed when a given command is parsed. This callback then receives these settings as a paramater. The function must return an `int` that represents the application exit code.

If you assign a default value to a parameter, it will not get triggered. Should you wish to use default values, define them using `.Default()` (see lower).

### Primitive parsers

Each of your options must have a primitive parser specifying its meaning and usage. *Sparky* allows you to create 3 types of parameters:
1. *positional arguments*: they are parsed in the order they are defined. String values must not be empty (this applies to following two types as well).
```cs
// Sparky.Argument(string name, string description)
var projectPathParser = Sparky.Argument("project_path", "Path to the .csproj file");
```
2. *options*: either short, long, or both. Strings for short options must begin with `-`, followed by exactly one non `-` ASCII character. Long options begin with `--`, followed by one non `-` ASCII character and then by one or more ASCII characters. `-h` and `--help` are reserved and already predefined to display a help description - they must not be overwritten.
```cs
// Sparky.Option(string short, string long, string description)
// Sparky.Option(string shortOrLong, string description)
var configurationParser = Sparky.Option("-c", "--config", "Build configuration").Default("Debug");
```
3. *flags*: boolean switches. Their format is identical to either a short option or a long option.
```cs
var noCacheParser = Sparky.Flag("--no-cache", "Disables build cache");
```
As seen in the example, primitive parsers can be assigned a default value using `.Default(T value)` to make them optional. Otherwise, they are required. The complete list of builder methods can be seen in [Builder](#Builder pattern).

#### Edge cases
- if a parameter is defined more than once on the command line, it is not considered erroneous - only its first occurence is taken into account
- two options or flags cannot share the same switches, otherwise an error is returned

### Composition
To build the final parser, you compose individual (primitive) parser together using the `Map()` method, which returns a `Sparky<T>` class (e.g. `Sparky<BuildSettings>`) representing the parser. It takes in a factory function for `Settings`, followed by the exact amount of parsers needed to satisfy the function. Notice that the factory function allows you to explicitely specify how to marshall parsed values and use them to instantiate your `Setting`.
```cs
var buildArgsParser = Sparky.Map(
    (path, config, noCache) => new BuildSettings(path, config, noCache),
    projectPathParser,
    configurationParser,
    noCacheParser
);
```
> Note: the `Map()` method can take in no more than 16 parsers.

This type of parser could be all you need if all you desire is calling a program with one command, some options and arguments. However, you might find the need to extend the command for additional subcommands...

### Multicommand parsers
To clarify, a root command could be `git`, while `push` or `pull` are its subcommands with their respective parameters. Naturally, you can recursively extend subcommands for more subcommands (e.g. git remote add)! For this purpose, *Sparky* offers
- `.Subcommand(string name, Sparky<T> argsParser, Func<T, int> handler)`: consumes the name of the subcommand and binds parsed data to the callback handler. Returns a ready-to-be-run `Sparky<Func<int>>`.
- `.Or(Sparky<Func<int>> nextCommand)` 

Both return - you guess it - a `Sparky` class. We're building parsers from parsers, aren't we...
```cs
var parser = Sparky
    .Subcommand("build", buildArgsParser, RunBuild)
    .Or(Sparky.Subcommand("test", testArgsParser, RunTest))
    .Or(Sparky.Subcommand("publish", publishArgsParser, RunPublish))
```
You end up with an oriented tree of parsers. It is essential to note that if there exists a path between parsers within this tree and they share a name, option name, or a flag name, the "deepest" variant is taken.

### Global Command
Defining global level parameters is almost identical to defining commands. You start by defining a `record` to hold the parameters, then define its parser.
```cs
public record GlobalSettings(bool Verbose, string filename);
var globalParser = Sparky.Map(
    (verbose, filename) => new GlobalSettings(verbose, filename),
    Sparky.Flag("-v", "Verbose mode"),
    Sparky.Argument("filename", "Config file")
);
```
Finally, you wrap the subcommands parser into this global parser.
```cs
var globalParser = parser.WithGlobals(globalParser);
```
Of course, you do not have to have any global parameters and just use `parser`.

### Running a Parser
To parse CL arguments and run, you simply call `.ParseAndRun(string[] args)` with `args` (as you receive them from your `Main`) on your top level parser.
```cs
int code = globalParser.ParseAndRun(args);
```
The `.ParseAndRun(string[] args)` method is a shorthand for invoking two methods:
1. `.Parse()` parses command line arguments and returns `ParseResult<Func<int>>`, represented by either `ParseSuccess` or `ParseFailure`. `ParseFailure` contains an attribute `.Errors`, which is a list of `SparkyError(ErrorType type, string msg)`.
2. `.Run(Sparky<Func<int>>)` accepts the parsed arguments (returned from `Parse()`) and either invokes defined callbacks (in the case of `ParseSuccess`), or displays a parsing error to the console and returns (in the case of `ParseFailure`). It returns an application exit code.

Note you're allowed to only run `.Parse()` on your main parser and handle the result or failure yourself.

### Tokenization
*Sparky* support chaining of flags: `rm -rf` is equal to `rm -r -f`. However, all other combinations of parameters must be separated with a space. Specifying values for options can be done with or without a space (`-v1` or `-v 1`).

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
- `.Serialize(Func<in string, out T>)`: `Sparky` will handle parsing of primitive types for you. Should you
wish an option or parameter to have a non-primitive type, you can serialize the passed string value yourself.

### Input Semantics
