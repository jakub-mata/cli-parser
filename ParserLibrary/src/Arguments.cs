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
        Alias Aliases;
        T? Default;

        protected OptionType(
            string name,
            string description,
            bool isRequired
        ) : base(name, description, isRequired)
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
            return this;
        }

        public override abstract Parser<T> Build();
    }

    /// <summary>
    /// A class representing an option - a setting which contains a parameter.
    /// </summary>
    /// <typeparam name="T">The type which the related string value is cast to.</typeparam>
    public sealed class Option<T> : OptionType<T>
    {
        public Option(string name, string description) : base(name, description, false)
        {
        }

        public Option(string name, string shortAlias, string description) : this(name, description)
        {
            AddShortAlias(shortAlias);
        }

        public override Parser<T> Build()
        {
            return null;
        }
    };


    /// <summary>
    /// Flag is a special case of Option with zero parameters and boolean values.
    /// </summary>
    public sealed class Flag : OptionType<bool>
    {
        public Flag(string name, string description) : base(name, description, false) {}
        public Flag(string name, string shortAlias, string description) : this(name, description)
        {
            AddShortAlias(shortAlias);
        }
        public override Parser<bool> Build()
        {
            return null;
        }
    }

    public sealed class PositionalArgument<T> : Setting<T>
    {
        public PositionalArgument(string name, string description) : base(name, description, false) {}
        public override Parser<T> Build()
        {
            return null;
        }
    }
}