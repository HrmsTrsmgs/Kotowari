using System.Diagnostics.CodeAnalysis;

namespace Marimo.Kotowari.Core;

/// <summary>一つ以上の成功値を順に集めます。最初の子が失敗すれば開始位置で失敗し、それ以降の失敗では、それまでの値と失敗した子の終了位置で成功します。</summary>
/// <param name="parser">反復するパーサー。成功した場合は入力位置を変える必要があります。</param>
/// <typeparam name="T">反復して集める各成功値の型。</typeparam>
public class OneOrMoreParser<T>(Parser<T> parser) : Parser<IEnumerable<T>>
{
    /// <summary>最低1回、上限なしの反復を共通の回数制御に委ねます。</summary>
    readonly RepeatParser<T> repetition = new(parser, min: 1, max: null);

    /// <summary>1つ以上の要素を繰り返し解析します。</summary>
    /// <exception cref="InvalidOperationException">要素パーサーが入力位置を進めずに成功した場合にスローされます。</exception>
    protected internal override bool TryParseCore(Cursol start, out Cursol next, [MaybeNullWhen(false)] out IEnumerable<T> parsed)
        => repetition.TryParseCore(start, out next, out parsed);
}
