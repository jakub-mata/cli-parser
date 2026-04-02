namespace ParserLibrary;

using Alias = HashSet<string>;

public static partial class Parser
{
    public abstract class Setting<T>
    {
        protected string Name;
        protected string Description;
        protected bool IsRequired;
        protected Predicate<T>? Filter;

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
        /// A filter to be applied to the parsed value.
        /// </summary>
        /// <param name="filter">A predicate validating the value. If a value
        /// passed at runtime by the user does not pass through the filter,
        /// ParseFailure is returned from the top parser.</param>
        /// <returns>This setting.</returns>
        public Setting<T> SetFilter(Predicate<T> filter)
        {
            Filter = filter;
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
        Alias Alias;
        T? Default;

        protected OptionType(
            string name,
            string description,
            bool isRequired,
            string alias
        ) : base(name, description, isRequired)
        {
            Alias = [alias];
        }

        /// <summary>
        /// Adds an alias for the optiontype. It must start with either '-' for a short
        /// option or flag, or '--' for a long option. See README.md.
        /// </summary>
        /// <param name="alias">The alias to be added.</param>
        /// <returns>This optiontype</returns>
        /// <exception cref="System.ArgumentException">When the alias conflics with another.</exception>
        public OptionType<T> AddAlias(string alias)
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
        public Option(string name, string alias, string description) : base(name, description, false, alias)
        {
            // TODO: Validate longAlias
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
        public Flag(string name, string alias, string description) : base(name, description, false, alias) {}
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