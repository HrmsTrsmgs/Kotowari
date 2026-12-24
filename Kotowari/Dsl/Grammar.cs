namespace Marimo.Kotowari.Dsl;

/// <summary>Creates rules for a grammar.</summary>
public static class Grammar
{
    /// <summary>Matches a single specified character.</summary>
    public static Parser<char> Char(char character) => throw new NotImplementedException();

    /// <summary>Matches one of the specified characters.</summary>
    public static Parser<char> Chars(string characters) => throw new NotImplementedException();

    /// <summary>Matches one character that satisfies the predicate.</summary>
    public static Parser<char> Char(Func<char, bool> predicate) => throw new NotImplementedException();

    /// <summary>Matches the specified text as a single literal.</summary>
    public static Parser<string> Text(string text) => throw new NotImplementedException();

    /// <summary>Resolves a rule during parsing so it can refer to a recursive grammar.</summary>
    public static Parser<T> Deferred<T>(Func<Parser<T>> resolve) => throw new NotImplementedException();
}

/// <summary>Combines rules that may produce values of different types.</summary>
public static class GrammarOperators
{
    extension<TLeft, TRight>(Parser<TLeft> self)
    {
        /// <summary>Matches both rules in order and keeps both values.</summary>
        public static Parser<(TLeft, TRight)> operator +(Parser<TLeft> left, Parser<TRight> right) =>
            throw new NotImplementedException();

        /// <summary>Matches both rules in order and keeps the right value.</summary>
        public static Parser<TRight> operator >>(Parser<TLeft> left, Parser<TRight> right) =>
            throw new NotImplementedException();

        /// <summary>Matches both rules in order and keeps the left value.</summary>
        public static Parser<TLeft> operator <<(Parser<TLeft> left, Parser<TRight> right) =>
            throw new NotImplementedException();

        /// <summary>Matches separated elements and keeps the element values.</summary>
        public static Parser<IReadOnlyList<TLeft>> operator %(Parser<TLeft> element, Parser<TRight> separator) =>
            throw new NotImplementedException();
    }

    extension<TFirst, TSecond, TThird>(Parser<(TFirst, TSecond)> self)
    {
        /// <summary>Appends a third value to the flat sequence result.</summary>
        public static Parser<(TFirst, TSecond, TThird)> operator +(
            Parser<(TFirst, TSecond)> left, Parser<TThird> right) => throw new NotImplementedException();
    }
}

/// <summary>Controls how a finite repetition range is interpreted.</summary>
public static class KotowariMode
{
    /// <summary>Includes the right endpoint of a finite repetition range until the returned scope is disposed.</summary>
    public static IDisposable InclusiveRangeEnd => throw new NotImplementedException();
}
