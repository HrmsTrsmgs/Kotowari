using Marimo.Kotowari.Core;
using System.Diagnostics.CodeAnalysis;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>異なる結果型を持つ子の成否とカーソルを引き継ぎ、成功値だけを変換する外部派生例。</summary>
/// <typeparam name="TChild">子が返す値の型。</typeparam>
/// <typeparam name="T">変換後の値の型。</typeparam>
/// <param name="parser">解析を委ねる子。</param>
/// <param name="convert">成功した子の値だけに適用する変換。</param>
internal sealed class ConvertingChildParser<TChild, T>(Parser<TChild> parser, Func<TChild, T> convert) : Parser<T>
{
    /// <summary>子が成功したときだけ値を変換し、成否にかかわらず子の終了位置を使う。</summary>
    /// <inheritdoc/>
    protected override bool TryParseCore(Cursol start, out Cursol next, [MaybeNullWhen(false)] out T parsed)
    {
        if (!TryParseChild(parser, start, out next, out var childParsed))
        {
            parsed = default;
            return false;
        }

        parsed = convert(childParsed);
        return true;
    }
}
