# Review

## First impression

My first impression of the project is positive. The parser combinator approach is interesting and feels clean. I like that the library builds the parser from small, independent functions instead of using reflection or one large builder. It feels more explicit and easier to reason about.

### README review

The README does a good job explaining the main ideas. The structure is clear, and the sections about primitive parsers, composition, multicommand parsers, and global commands help me understand how the system works. The short code examples are useful and make the concepts easier to follow, and after reading it I have a good idea of how the authors expect the library to be used.

The example program is good because it covers almost all features of the library. It does not show subcommands, which makes sense, because this example is based on GNU time. At the same time, the documentation is missing some things. It focuses mainly on what the library can do, but it does not clearly explain its limits. There is no clear statement about what is out of scope or what kind of problems this library is not designed to solve, so I have to guess where the boundaries are.

Some parts of the README are quite dense, especially the API description. While the detail is useful, it makes it harder to quickly find key information. Adding a short “quick usage” section could help new users get started faster. The build instructions are clear, the required .NET version is listed at the top, and the commands to build and run the example are easy to follow. Overall, the README is solid, explains the design well, and demonstrates how to use the library, but it could better define its scope and improve readability.

### Typos and minor issues

There are a few minor typos and inconsistencies in the docs and code.

- _excells_ instead of _excels_ (in the `README.md`)
- _delimeter_ instead of _delimiter_ (in multiple files)
- in `README.md` you talk about `MultipleValues` method but the actual method in the code is `SetMultipleValues`

## High-Level Review

### Error handling

Instead of collecting a list of errors, the API should throw an exception as soon as the first error is encountered. Collecting errors in parsers usually leads to cascading failures. Once the initial parsing state is broken by a syntax error, continuing the execution only generates misleading downstream errors. Furthermore, returning an error list relies on the caller to manually check the result before proceeding. If they forget, the application continues with invalid data. Throwing an exception guarantees a fail-fast mechanism, prevents the parser from struggling through a corrupted state, and provides a clear stack trace for debugging.

### Configurable delimiter

The ability to configure the delimiter should be removed entirely, and the standard delimiter should be hard-coded. Please see [YAGNI](https://en.wikipedia.org/wiki/You_aren%27t_gonna_need_it). Common command-line tools rely on established conventions, and letting users customize the delimiter does not bring any practical value. It only makes the parsing logic and the API itself unnecessarily more complicated. Just the thought of implementing a custom delimiter and dealing with character conflicts terrifies me.

### ParseAndRun

The `ParseAndRun` method should be removed from the API because it combines two separate operations and therefore violates the [SoC Principle](https://en.wikipedia.org/wiki/Separation_of_concerns). The caller should be forced to invoke Parse and Run separately and explicitly. Parsing the input and then executing the logic are distinct concerns with different failure modes. Combining them into one helper method obscures the real intent of the API, makes unit testing harder, and limits clarity.

### XML Documentation and Contracts

The library uses standard C# XML documentation comments, which are well-structured and provide good IntelliSense support. The technical contract is incomplete as it fails to define boundary conditions or specific error states. Since the library avoids exceptions for user input, the documentation should instead specify which Error records are returned for specific failures (such as providing more arguments than allowed by `SetMultipleValues`).

## Writing numactl

Instead of building the parser with imperative branching, I defined a set of valid execution paths and combined them using parser combinators.

The easiest part was mapping the basic flags and options. Converting -s or -m into booleans and strings felt straightforward, and implementing a custom regex validator via `SetFilter` made it easy to handle node lists like `0-1,3` while keeping the parsing logic clean and safe.

The main challenge was numactl’s strict mutual exclusivity, since options like --membind and --preferred cannot be used together. Since the library does not provide a native way to define exclusive groups, I handled this by modeling the parser as several separate paths and combining them with `.Or()`.

This gave me four main paths: an info-only mode, a membind mode, a preferred mode, and a default command-only mode. By chaining them with `infoParser.Or(execMem).Or(execPref)...`, the parser can fall through to the next valid path or fail when the user provides an invalid combination. In practice, this turned out to be a useful workaround for the lack of built-in exclusivity groups.

## Detailed Comments

### Documentation

In `ParseResult.cs`, the `ParseFailure<T>` record contains a `<typeparam name="FuncT">` tag that does not match the actual generic parameter `<T>`, likely a leftover from a previous refactoring.

The documentation says `SetFilter` returns a `ParseFailure`, but this does not make sense. `SetFilter` is used during the configuration phase to set up rules, so it should only return the builder object to allow for method chaining. A ParseFailure is a result of the actual parsing phase, which happens much later.

The documentation for `ParseFailure` is also unclear regarding the relationship between the `Errors` list and the `IsMatchFailure` flag. It is not specified if `Errors` is populated when `IsMatchFailure` is true, or if it can contain errors even when the input matches the expected pattern. Furthermore, it might be more consistent to use a specific error type for match failures instead of a separate boolean flag.

### Map method

In `Map.cs`, the `Map<TResult>` method utilizes a `Delegate` factory parameter along with an `IParser[]` parsers array. This implementation unfortunately bypasses compile-time type checking entirely because `IParser` is a non-generic interface that loses the specific type information of the underlying parser.

#### Problem example

A user could provide a factory function that expects an `int` while passing a `Parser<string>` as the corresponding parser. This code will compile without errors but will crash at runtime when the library attempts to invoke the delegate with the wrong types.

```cs
// This compiles but crashes at runtime
Parser.Map(
    (int age) => new User(age),
    new Parser.Option<string>("name", "-n", "description").Build() // Parser<string> passed instead of Parser<int>
);
```

### SetMultipleValues type mismatch?

If `Option<T>` is defined with a single type like `int` or `string`, but it also has a `SetMultipleValues(n)` method, how is the result handled? Does it return a single value or a collection, and isn't there a type mismatch?
