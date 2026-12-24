namespace Marimo.Kotowari.Dsl;

/// <summary>A candidate public grammar rule with a typed success value.</summary>
public sealed class Parser<T>
{
    /// <summary>Parses the entire input according to this rule.</summary>
    public ParseResult<T> ParseAll(string input) => throw new NotImplementedException();

    /// <summary>Transforms the value produced by a successful match.</summary>
    public Parser<TResult> Producing<TResult>(Func<T, TResult> produce) => throw new NotImplementedException();

    /// <summary>Registers an action for a match accepted by the parse.</summary>
    public Parser<T> OnAccepted(Action<T> action) => throw new NotImplementedException();

    /// <summary>Specifies the whitespace grammar for this rule.</summary>
    public Parser<T> WithWhiteSpace(Parser<char> whitespace) => throw new NotImplementedException();

    /// <summary>Matches this rule without applying inherited whitespace inside it.</summary>
    /// <remarks>
    /// Inner rules can specify their own whitespace. The enclosing whitespace rule applies after a successful match.
    /// </remarks>
    public Parser<T> Raw() => throw new NotImplementedException();

    /// <summary>Tries the alternatives in order.</summary>
    public static Parser<T> operator /(Parser<T> left, Parser<T> right) => throw new NotImplementedException();

    /// <summary>Matches the rule zero or one time.</summary>
    public static Parser<IReadOnlyList<T>> operator -(Parser<T> parser) => throw new NotImplementedException();

    /// <summary>Matches the rule zero or more times.</summary>
    public static Parser<IReadOnlyList<T>> operator ~(Parser<T> parser) => throw new NotImplementedException();

    /// <summary>Matches the rule one or more times.</summary>
    public static Parser<IReadOnlyList<T>> operator +(Parser<T> parser) => throw new NotImplementedException();

    /// <summary>Matches the rule an exact number of times.</summary>
    public static Parser<IReadOnlyList<T>> operator *(Parser<T> parser, int count) => throw new NotImplementedException();

    /// <summary>Matches the rule a number of times within a range.</summary>
    public static Parser<IReadOnlyList<T>> operator *(Parser<T> parser, Range count) => throw new NotImplementedException();

    /// <summary>Checks that the rule fails without consuming input.</summary>
    public static Parser<ValueTuple> operator !(Parser<T> parser) => throw new NotImplementedException();
}

/// <summary>The outcome of parsing input.</summary>
public sealed class ParseResult<T>
{
    /// <summary>Indicates whether the input matched.</summary>
    public bool IsSuccess => throw new NotImplementedException();

    /// <summary>Gets the value produced by a successful parse.</summary>
    public T Value => throw new NotImplementedException();
}
