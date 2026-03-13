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
        protected Func<string, T>? Serializer;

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
        public Setting<T> Required()
        {
            IsRequired = true;
            return this;
        }

        public Setting<T> SetFilter(Predicate<T> filter)
        {
            Filter = filter;
            return this;
        }

        public Setting<T> SetSerializer(Func<string, T> serializer)
        {
            Serializer = serializer;
            return this;
        }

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

        // BUILDER
        public OptionType<T> AddAlias(string alias)
        {
            return this;
        }

        public OptionType<T> AddAlias(char alias)
        {
            return this;
        }

        public override abstract Parser<T> Build();
    }

    public sealed class Option<T> : OptionType<T>
    {
        /* When a limitless amount of option parameters can be passed. This means all following
        characters, up until a possible delimeter, is understood to be this option's
        parameter.
        */
        public const ushort LIMITLESS = ushort.MaxValue;
        private ushort AmountOfValues = 1;

        public Option(string name, string longAlias, string description) : base(name, description, false, longAlias)
        {
            // TODO: Validate longAlias
        }

        public Option(string name, char shortAlias, string description) : base(name, description, false, $"{shortAlias}") {}

        /// <summary>
        /// Sets the amount of parameters to be expected after the option is declared. Default is 1.
        /// Only the exact amount is then required.
        /// </summary>
        /// <param name="amount">The amount of parameters to expect.</param>
        public Option<T> SetMultipleValues(ushort amount)
        {
            AmountOfValues = amount;
            return this;
        }

        public override Parser<T> Build()
        {
            throw new NotImplementedException();
        }
    };

    public sealed class Flag : OptionType<bool>
    {
        public Flag(string name, string alias, string description) : base(name, description, false, alias) {}
        public override Parser<bool> Build()
        {
            throw new NotImplementedException();
        }
    }

    public sealed class PositionalArgument<T> : Setting<T>
    {
        public PositionalArgument(string name, string description) : base(name, description, false) {}
        public override Parser<T> Build()
        {
            throw new NotImplementedException();
        }
    }
}