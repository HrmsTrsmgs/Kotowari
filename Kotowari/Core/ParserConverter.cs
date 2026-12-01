using System.Diagnostics.CodeAnalysis;

namespace Marimo.Kotowari.Core;

/// <summary>子の成功値だけを変換し、子の成否と解析後のカーソルを保ちます。</summary>
/// <param name="parser">変換前の値を返すパーサー。</param>
/// <param name="converter">成功値を変換する関数。子が失敗した場合は呼ばれません。</param>
/// <typeparam name="U">子の成功値の型。</typeparam>
/// <typeparam name="T">変換後の値の型。</typeparam>
public class ParserConverter<U, T>(Parser<U> parser, Func<U, T> converter) : Parser<T>
{
    /// <summary>変換元の値と変換後にも返すカーソルを得るための子。</summary>
    Parser<U> Parser { get; } = parser;
    /// <summary>子が成功した場合にだけ、その値を結果型へ写す関数。</summary>
    Func<U, T> Converter { get; } = converter;

    /// <summary>値の変換関数を保ったまま、変換元のシーケンス内部に空白規則を渡します。</summary>
    internal ParserConverter<U, T> PrepareSourceWhiteSpace<TWhiteSpace>(Parser<TWhiteSpace> whiteSpace)
        => new(Parser.PrepareWhiteSpace(whiteSpace), Converter);

    /// <summary>基底の変換パーサーでは変換元の構造へ空白規則を渡します。</summary>
    /// <typeparam name="TWhiteSpace">空白規則が返す値の型。</typeparam>
    /// <param name="whiteSpace">変換元の字句境界で使用する空白規則。</param>
    /// <returns>空白規則を変換元へ適用した変換パーサー。</returns>
    internal override Parser<T> PrepareWhiteSpace<TWhiteSpace>(Parser<TWhiteSpace> whiteSpace)
        => GetType() == typeof(ParserConverter<U, T>)
            ? PrepareSourceWhiteSpace(whiteSpace)
            : this;

    /// <inheritdoc/>
    protected internal override bool TryParseCore(Cursol start, out Cursol next, [MaybeNullWhen(false)] out T parsed)
    {
        if (!Parser.TryParseCore(start, out next, out var childParsed))
        {
            parsed = default;
            return false;
        }

        parsed = Converter(childParsed);
        return true;
    }
}
