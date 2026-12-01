using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Marimo.Kotowari.Core;

/// <summary>子が失敗するまで成功値を順に集めます。最初から失敗しても空の列で成功し、停止した子のカーソルを返します。</summary>
/// <param name="parser">反復するパーサー。成功した場合は入力位置を変える必要があります。</param>
public class ZeroOrMoreParser<T>(Parser<T> parser) : Parser<IEnumerable<T>>
{
    readonly RepeatParser<T> repetition = new(parser, min: 0, max: null);

    /// <summary>要素を繰り返し解析します。</summary>
    /// <exception cref="InvalidOperationException">要素パーサーが入力位置を進めずに成功した場合にスローされます。</exception>
    protected internal override bool TryParseCore(Cursol start, out Cursol next, [MaybeNullWhen(false)] out IEnumerable<T> parsed)
        => repetition.TryParseCore(start, out next, out parsed);
}
