using System.Diagnostics.CodeAnalysis;

namespace Marimo.Kotowari.Core;

/// <summary>一つ以上の成功値を順に集めます。最初の子が失敗すれば開始位置で失敗し、それ以降の失敗では、それまでの値と失敗した子の終了位置で成功します。</summary>
/// <param name="parser">反復するパーサー。成功した場合は、親から継承した空白以外の入力を消費する必要があります。</param>
/// <typeparam name="T">反復して集める各成功値の型。</typeparam>
public class OneOrMoreParser<T>(Parser<T> parser) : Parser<IEnumerable<T>>
{
    /// <summary>最低1回、上限なしの反復を共通の回数制御に委ねます。</summary>
    readonly RepeatParser<T> repetition = new(parser, min: 1, max: null);

    /// <summary>基底型の場合は反復境界へ親の空白規則を渡します。</summary>
    /// <typeparam name="TWhiteSpace">空白規則が返す値の型。</typeparam>
    /// <param name="whiteSpace">反復要素の間に使用する空白規則。</param>
    /// <returns>構成し直した反復、または派生型の解析を保つこのパーサー。</returns>
    internal override Parser<IEnumerable<T>> PrepareWhiteSpace<TWhiteSpace>(Parser<TWhiteSpace> whiteSpace)
        => GetType() == typeof(OneOrMoreParser<T>)
            ? repetition.WithWhiteSpaceBetweenItems(whiteSpace)
            : this;

    /// <summary>1つ以上の要素を繰り返し解析します。</summary>
    /// <exception cref="InvalidOperationException">親から継承した空白を除いて、要素が入力を消費せずに成功した場合にスローされます。</exception>
    protected internal override bool TryParseCore(Cursol start, out Cursol next, [MaybeNullWhen(false)] out IEnumerable<T> parsed)
        => repetition.TryParseCore(start, out next, out parsed);

    /// <inheritdoc/>
    internal override bool TryParseWithoutValueCore(Cursol start, out Cursol next)
        => GetType() == typeof(OneOrMoreParser<T>)
            ? repetition.TryParseWithoutValue(start, out next)
            : base.TryParseWithoutValueCore(start, out next);
}
