using System.Collections.Generic;
using System;
using ParserLibrary.Internal;
using System.Linq;
using System.Data.SqlTypes;

namespace ParserLibrary;


using Alias = HashSet<string>;

public static partial class Parser
{
    public abstract class Setting<T>
    {
        protected string Name;
        protected string Description;
        protected bool IsRequired;
        protected Predicate<T>? Validator;
        protected virtual ArgumentMetadata Metadata
        {
            get => new ArgumentMetadata(
                Name,
                Description,
                typeof(T).Name,
                IsRequired,
                null
            );
        }

        protected Setting(
            string name,
            string description,
            bool isRequired
        )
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
        /// ParseFailure is returned from the top parser.</param>
        /// <returns>This setting.</returns>
        public Setting<T> SetValidator(Predicate<T> validator)
        {
            Validator = validator;
            return this;
        }

        /// <summary>
        /// Builds the setting.
        /// </summary>
        /// <returns>A parser for the setting.</returns>
        public abstract Parser<T> Build();
    }

    public abstract class OptionType<T> : Setting<T>
    {
        protected Alias Aliases;
        protected T? Default;

        protected override ArgumentMetadata Metadata
        {
            get => new ArgumentMetadata(
                Name,
                Description,
                typeof(T).Name,
                IsRequired,
                Default?.ToString()
            );
        }

        protected OptionType(
            string name,
            string description,
            bool isRequired
        ) : base($"--{name}", description, isRequired)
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
                throw new FormatException("given alias is not a valid short option");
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
                throw new FormatException("given alias is not a valid short option");
            }
            Aliases.Add(alias);
            return this;
        }

        public OptionType<T> AddDefault(T value)
        {
            Default = value;
            return this;
        }

        public override Parser<T> Build()
        {
            if (!ValidateAliases())
            {
                throw new FormatException("at least one of the aliases is neither a short nor a long option");
            }
            return BuildImpl();
        }

        protected abstract Parser<T> BuildImpl();

        protected bool DoesNameMatchAlias(OptionToken opt) => Aliases.Contains(opt.Name);
        protected bool DoesNameMatchAlias(ShortGroupToken sg) => Aliases.Any(alias => sg.Characters.Contains(alias[1..]));
        protected bool DoesNameStartWithAlias(ShortGroupToken sg) => Aliases.Any(alias => sg.Characters.StartsWith(alias[1..]));
        protected bool IsDefaultSet() => Default != null;
        private static bool IsValidShortOption(string name) => name.Length == 2 && name.StartsWith('-') && name[1] != '-';
        private static bool IsValidLongOption(string name) => name.Length > 2 && name.StartsWith("--") && name[2] != '-';
        private bool ValidateAliases() => Aliases.Any(alias => IsValidLongOption(alias) || IsValidShortOption(alias));
    }

    /// <summary>
    /// A class representing an option - a setting which contains a parameter.
    /// </summary>
    /// <typeparam name="T">The type which the related string value is cast to.</typeparam>
    public sealed class Option<T> : OptionType<T>
    {
        public Option(string name, string description) : base(name, description, false) {}

        public Option(string name, string shortAlias, string description) : base(name, description, false)
        {
            AddShortAlias(shortAlias);
        }

        protected override Parser<T> BuildImpl()
        {
            Func<IReadOnlyList<Token>, ParseResult<T>> func = (tokens) =>
            {
                for (int i = 0; i < tokens.Count; i++)
                {
                    if (IsShortGroupTokenMatch(tokens[i]))
                    {
                        var sg = (ShortGroupToken)tokens[i];
                        var matchedAlias = Aliases.First(alias => sg.Characters.StartsWith(alias[1..]));
                        if (matchedAlias.Length == sg.RawValue.Length)
                        {
                            return MatchValue(i, tokens);
                        }
                        var stringValue = sg.Characters[matchedAlias.Length..];
                        try
                        {
                            T parsedValue = (T)Convert.ChangeType(stringValue, typeof(T));
                            var remaining = tokens.Where((_, index) => index != i).ToList();
                            return new ParseSuccess<T>(parsedValue, remaining);
                        }
                        catch (Exception ex)
                        {
                            return new ParseFailure<T>(new TypeCastError(ex.Message));
                        }
                    }

                    if (IsOptionMatch(tokens[i]))
                    {
                        return MatchValue(i, tokens);
                    }
                }

                if (IsRequired)
                {
                    return new ParseFailure<T>(new MissingRequired(Name));
                }

                if (IsDefaultSet())
                {
                    return new ParseSuccess<T>(Default!, tokens);
                }
                return new MatchFailure<T>();
                    
            };
            return new Parser<T>(func, [Metadata]);
        }

        private ParseResult<T> MatchValue(int optIndex, IReadOnlyList<Token> tokens)
        {    
            if (optIndex + 1 < tokens.Count)
            {
                try
                {
                    Token val = tokens[optIndex + 1];
                    T parsedValue = (T)Convert.ChangeType(val.RawValue, typeof(T));
                    var remaining = tokens.Where( (_, index) =>
                        index != optIndex && index != (optIndex + 1)
                    ).ToArray();
                    return new ParseSuccess<T>(
                        parsedValue,
                        remaining
                    );
                }
                catch (Exception ex)
                {
                    return new ParseFailure<T>(new TypeCastError(ex.Message));
                }
            }
            return new ParseFailure<T>(new MissingRequired(Name));
        }

        private bool IsOptionMatch(Token token) => token is OptionToken opt && DoesNameMatchAlias(opt)
            || token is ShortGroupToken exactSg && Aliases.Contains(exactSg.RawValue);
        private bool IsShortGroupTokenMatch(Token token) => token is ShortGroupToken sg && DoesNameStartWithAlias(sg);
    };


    /// <summary>
    /// Flag is a special case of Option with zero parameters and boolean values.
    /// </summary>
    public sealed class Flag : OptionType<bool>
    {
        public Flag(string name, string description) : base(name, description, false) {}
        public Flag(string name, string shortAlias, string description) : base(name, description, false)
        {
            AddShortAlias(shortAlias);
        }
        protected override Parser<bool> BuildImpl()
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

                ShortGroupToken? sg = (ShortGroupToken?)tokens.FirstOrDefault(IsShortGroupTokenMatch);
                if (sg != null)
                {
                    return HandleShortGroupToken(tokens, sg);
                }
                return new MatchFailure<bool>();
            } 
            return new Parser<bool>(func, [Metadata]);
        }

        private bool IsOptionMatch(Token token) => token is OptionToken opt && DoesNameMatchAlias(opt);
        private bool IsShortGroupTokenMatch(Token token) => token is ShortGroupToken sg && DoesNameMatchAlias(sg);

        private ParseResult<bool> HandleOptionToken(IReadOnlyList<Token> tokens, OptionToken token) => new ParseSuccess<bool>(true, [.. tokens.Where(t => t != token)]);
        private ParseResult<bool> HandleShortGroupToken(IReadOnlyList<Token> tokens, ShortGroupToken token)
        {
            string matchedAlias = Aliases.FirstOrDefault(token.Characters.Contains) ?? Name;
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
        public PositionalArgument(string name, string description) : base(name, description, false) {}
        public override Parser<T> Build()
        {
            Func<IReadOnlyList<Token>, ParseResult<T>> func = (tokens) =>
            {
                for (int i = 0; i < tokens.Count; i++)
                {
                    if (tokens[i] is ValueToken val)
                    {
                        return MatchValue(val, tokens.Where((_, index) => index != i).ToList());    
                    }
                }
                if (IsRequired)
                {
                    return new ParseFailure<T>(new MissingRequired(Name));
                }
                return new MatchFailure<T>();
            };
            return new Parser<T>(func, [Metadata]);
        }

        private static ParseResult<T> MatchValue(ValueToken val, List<Token> remaining)
        {
            try
            {
                T parsedValue = (T)Convert.ChangeType(val.Value, typeof(T));
                return new ParseSuccess<T>(parsedValue, remaining);
            }
            catch (Exception ex)
            {
                return new ParseFailure<T>(new TypeCastError(ex.Message));
            } 
        }
    }
}