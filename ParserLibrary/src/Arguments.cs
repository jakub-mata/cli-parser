using System;
using System.Collections.Generic;
using System.Linq;
using ParserLibrary.Internal;

namespace ParserLibrary;

using Alias = HashSet<string>;

public static partial class Parser
{
    public abstract class Setting<T>
    {
        protected string Name { get; private set; }
        protected string Description { get; private set; }
        protected bool IsRequired { get; private set; }
        private Func<T, ValidationError?>? Validator;
        protected virtual ArgumentMetadata Metadata
        {
            get =>
                new ArgumentMetadata(Name, [Name], Description, typeof(T).Name, IsRequired, null);
        }

        protected Setting(string name, string description, bool isRequired)
        {
            Name = name;
            Description = description;
            IsRequired = isRequired;
        }

        /// <summary>
        /// Sets the setting to be required.
        /// </summary>
        /// <returns>This setting</returns>
        public Setting<T> Required()
        {
            IsRequired = true;
            return this;
        }

        /// <summary>
        /// A validator to be applied to the parsed value.
        /// </summary>
        /// <param name="validator">A predicate validating the value. If a value
        /// passed at runtime by the user does not pass the validator,
        /// it should return an Error, @see Error.</param>
        /// <returns>This setting.</returns>
        public Setting<T> SetValidator(Func<T, ValidationError?> validator)
        {
            Validator = validator;
            return this;
        }

        protected ValidationError? IsValidated(T value)
        {
            if (value == null)
            {
                return null;
            }

            return Validator?.Invoke(value);
        }

        /// <summary>
        /// Builds the setting.
        /// </summary>
        /// <returns>A parser for the setting.</returns>
        public Parser<T> Build()
        {
            if (IsSettingStateInvalid())
            {
                throw new ArgumentException("Invalid setting state");
            }
            return BuildImpl();
        }

        protected abstract Parser<T> BuildImpl();

        private static bool IsOnlyWhiteSpace(string s) => s.Trim().Length == 0;

        private bool IsSettingStateInvalid() =>
            IsOnlyWhiteSpace(Name) || IsOnlyWhiteSpace(Description);
    }

    public abstract class OptionType<T> : Setting<T>
    {
        protected Alias Aliases;
        protected T? _default { get; private set; }

        protected override ArgumentMetadata Metadata
        {
            get =>
                new ArgumentMetadata(
                    Name,
                    Aliases.ToArray(),
                    Description,
                    typeof(T).Name,
                    IsRequired,
                    _default?.ToString()
                );
        }

        protected OptionType(string name, string description, bool isRequired)
            : base($"--{name}", description, isRequired)
        {
            Aliases = [$"--{name}"];
        }

        /// <summary>
        /// Adds a short alias for the option or flag. Must start with '-' followed
        /// by exactly one non '-' ASCII character (e.g. "-c").
        /// </summary>
        /// <param name="alias">The short alias to be added.</param>
        /// <returns>This optiontype</returns>
        /// <exception cref="System.ArgumentException">When the alias conflicts with another.</exception>
        public OptionType<T> AddShortAlias(string alias)
        {
            if (!IsValidShortOption(alias))
            {
                throw new ArgumentException("given alias is not a valid short option");
            }
            Aliases.Add(alias);
            return this;
        }

        /// <summary>
        /// Adds a long alias for the option or flag. Must start with '--' followed
        /// by one non '-' ASCII character and then one or more ASCII characters (e.g. "--config").
        /// The name is already registered as a long alias automatically.
        /// </summary>
        /// <param name="alias">The long alias to be added.</param>
        /// <returns>This optiontype</returns>
        /// <exception cref="System.ArgumentException">When the alias conflicts with another.</exception>
        public OptionType<T> AddLongAlias(string alias)
        {
            if (!IsValidLongOption(alias))
            {
                throw new ArgumentException("given alias is not a valid short option");
            }
            Aliases.Add(alias);
            return this;
        }

        public OptionType<T> AddDefault(T value)
        {
            _default = value;
            return this;
        }

        /// <summary>
        /// Sets the default value of an option. Alias of <see cref="AddDefault"/>.
        /// </summary>
        public OptionType<T> Default(T value) => AddDefault(value);

        protected override Parser<T> BuildImpl()
        {
            if (!AreAliasesValid())
            {
                throw new ArgumentException(
                    "at least one of the aliases is neither a short nor a long option or is a reserved keyword"
                );
            }
            return BuildImplImpl();
        }

        protected abstract Parser<T> BuildImplImpl();

        protected bool DoesNameMatchAlias(OptionToken opt) => Aliases.Contains(opt.Name);

        protected bool DoesNameMatchAlias(ShortGroupToken sg) =>
            GetAliasesWithoutPrefix().Any(sg.Characters.Contains);

        protected bool DoesNameStartWithAlias(ShortGroupToken sg) =>
            GetAliasesWithoutPrefix().Any(sg.Characters.StartsWith);

        protected bool IsDefaultSet() => _default != null;

        protected IEnumerable<string> GetAliasesWithoutPrefix() =>
            Aliases.Select(alias =>
            {
                if (alias.StartsWith("--"))
                {
                    return alias[2..];
                }
                return alias[1..];
            });

        private static bool IsValidShortOption(string name) =>
            name.Length == 2 && name.StartsWith('-') && name[1] != '-';

        private static bool IsValidLongOption(string name) =>
            name.Length > 2 && name.StartsWith("--") && name[2] != '-';

        private bool AreAliasesValid() =>
            Aliases.All(alias =>
                !IsNameReserved(alias) && (IsValidLongOption(alias) || IsValidShortOption(alias))
            );

        private static readonly string[] _reservedNames = ["--help", "-h"];

        private static bool IsNameReserved(string name) => _reservedNames.Contains(name);
    }

    /// <summary>
    /// A class representing an option - a setting which contains a parameter.
    /// </summary>
    /// <typeparam name="T">The type which the related string value is cast to.</typeparam>
    public sealed class Option<T> : OptionType<T>
    {
        public Option(string name, string description)
            : base(name, description, false) { }

        public Option(string name, string shortAlias, string description)
            : base(name, description, false)
        {
            AddShortAlias(shortAlias);
        }

        protected override Parser<T> BuildImplImpl()
        {
            Func<IReadOnlyList<Token>, ParseResult<T>> func = (tokens) =>
            {
                int index = 0;
                if (FindMatch(tokens, IsShortGroupTokenMatch, ref index))
                {
                    return MatchThisOrNextValue(index, tokens);
                }

                if (FindMatch(tokens, IsOptionMatch, ref index))
                {
                    return MatchNextValue(index, tokens);
                }

                return HandleFallThrough(tokens);
            };
            return new Parser<T>(func, [Metadata]);
        }

        private ParseResult<T> HandleFallThrough(IReadOnlyList<Token> tokens)
        {
            if (IsRequired)
            {
                return new ParseFailure<T>(new MissingRequired(Name));
            }

            if (IsDefaultSet())
            {
                return new ParseSuccess<T>(_default!, tokens);
            }
            return new MatchFailure<T>();
        }

        private static bool FindMatch(
            IReadOnlyList<Token> tokens,
            Predicate<Token> condition,
            ref int index
        )
        {
            index = tokens.TakeWhile(token => !condition(token)).Count();
            return !(index == tokens.Count);
        }

        private ParseResult<T> MatchNextValue(int optIndex, IReadOnlyList<Token> tokens)
        {
            if (optIndex + 1 >= tokens.Count)
            {
                return new ParseFailure<T>(new MissingRequired(Name));
            }

            try
            {
                Token val = tokens[optIndex + 1];
                T parsedValue = (T)Convert.ChangeType(val.RawValue, typeof(T));
                ValidationError? validationError = IsValidated(parsedValue);
                if (validationError != null)
                {
                    return new ParseFailure<T>(validationError);
                }

                var remaining = tokens
                    .Where((_, index) => index != optIndex && index != (optIndex + 1))
                    .ToArray();
                return new ParseSuccess<T>(parsedValue, remaining);
            }
            catch (Exception ex)
            {
                return new ParseFailure<T>(new TypeCastError(ex.Message));
            }
        }

        private ParseResult<T> MatchThisOrNextValue(int optIndex, IReadOnlyList<Token> tokens)
        {
            var sg = (ShortGroupToken)tokens[optIndex];
            var matchedAlias = Aliases.First(alias => sg.Characters.StartsWith(alias[1..]));

            // If consumed the entire string, it is just a regular short option
            // whose value ought to follow in the next arg
            if (matchedAlias.Length == sg.RawValue.Length)
            {
                return MatchNextValue(optIndex, tokens);
            }

            // Otherwise, the compact notation has been used and the value
            // is contained within this current token
            var stringValue = sg.Characters[(matchedAlias.Length - 1)..];
            try
            {
                T parsedValue = (T)Convert.ChangeType(stringValue, typeof(T));
                ValidationError? validationError = IsValidated(parsedValue);
                if (validationError != null)
                {
                    return new ParseFailure<T>(validationError);
                }
                var remaining = tokens.Where((_, index) => index != optIndex).ToList();
                return new ParseSuccess<T>(parsedValue, remaining);
            }
            catch (Exception ex)
            {
                return new ParseFailure<T>(new TypeCastError(ex.Message));
            }
        }

        private bool IsOptionMatch(Token token) =>
            token is OptionToken opt && DoesNameMatchAlias(opt)
            || token is ShortGroupToken exactSg && Aliases.Contains(exactSg.RawValue);

        private bool IsShortGroupTokenMatch(Token token) =>
            token is ShortGroupToken sg && DoesNameStartWithAlias(sg);
    };

    /// <summary>
    /// Flag is a special case of Option with zero parameters and boolean values.
    /// </summary>
    public sealed class Flag : OptionType<bool>
    {
        public Flag(string name, string description)
            : base(name, description, false) { }

        public Flag(string name, string shortAlias, string description)
            : base(name, description, false)
        {
            AddShortAlias(shortAlias);
        }

        protected override Parser<bool> BuildImplImpl()
        {
            if (IsRequired)
            {
                throw new FormatException("flags cannot be required");
            }

            ParseResult<bool> func(IReadOnlyList<Token> tokens)
            {
                Token? token = tokens.FirstOrDefault(IsOptionMatch);
                if (token != null)
                {
                    return HandleOptionToken(tokens, (OptionToken)token);
                }

                ShortGroupToken? sg = (ShortGroupToken?)
                    tokens.FirstOrDefault(IsShortGroupTokenMatch);
                if (sg != null)
                {
                    return HandleShortGroupToken(tokens, sg);
                }
                return new MatchFailure<bool>();
            }
            return new Parser<bool>(func, [Metadata]);
        }

        private bool IsOptionMatch(Token token) =>
            token is OptionToken opt && DoesNameMatchAlias(opt);

        private bool IsShortGroupTokenMatch(Token token) =>
            token is ShortGroupToken sg && DoesNameMatchAlias(sg);

        private ParseResult<bool> HandleOptionToken(
            IReadOnlyList<Token> tokens,
            OptionToken token
        ) => new ParseSuccess<bool>(true, [.. tokens.Where(t => t != token)]);

        private ParseResult<bool> HandleShortGroupToken(
            IReadOnlyList<Token> tokens,
            ShortGroupToken token
        )
        {
            string matchedAlias = GetAliasesWithoutPrefix().First(token.Characters.Contains);
            var newChars = token.Characters.Replace(matchedAlias, "");
            if (newChars.Length == 0)
            {
                return new ParseSuccess<bool>(true, tokens.Where(t => t != token).ToList());
            }

            IReadOnlyList<Token> remaining = tokens
                .Select(t => t != token ? t : new ShortGroupToken(newChars))
                .ToList();
            return new ParseSuccess<bool>(true, remaining);
        }
    }

    public sealed class PositionalArgument<T> : Setting<T>
    {
        public PositionalArgument(string name, string description)
            : base(name, description, false) { }

        protected override Parser<T> BuildImpl()
        {
            Func<IReadOnlyList<Token>, ParseResult<T>> func = (tokens) =>
            {
                var match = tokens.FirstOrDefault(token => token is ValueToken);
                if (match != null)
                {
                    return MatchValue((ValueToken)match, tokens.Where((t) => t != match).ToList());
                }

                // No match value, fallthrough
                if (IsRequired)
                {
                    return new ParseFailure<T>(new MissingRequired(Name));
                }
                return new MatchFailure<T>();
            };
            return new Parser<T>(func, [Metadata]);
        }

        private ParseResult<T> MatchValue(ValueToken val, List<Token> remaining)
        {
            try
            {
                T parsedValue = (T)Convert.ChangeType(val.Value, typeof(T));
                ValidationError? validationError = IsValidated(parsedValue);
                if (validationError != null)
                {
                    return new ParseFailure<T>(validationError);
                }
                return new ParseSuccess<T>(parsedValue, remaining);
            }
            catch (Exception ex)
            {
                return new ParseFailure<T>(new TypeCastError(ex.Message));
            }
        }
    }
}
