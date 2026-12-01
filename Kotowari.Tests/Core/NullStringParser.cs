using Marimo.Kotowari.Core;
using System.Diagnostics.CodeAnalysis;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>先頭が a なら null で成功し、それ以外は一文字進んで失敗する子を用意する。</summary>
internal sealed class NullStringParser : Parser<string?>
{
    /// <summary>一文字進んだ位置と null を出力し、開始位置の文字が a の場合だけ成功する。</summary>
    /// <inheritdoc/>
    protected override bool TryParseCore(Cursol start, out Cursol next, [MaybeNullWhen(false)] out string? parsed)
    {
        next = start.GoFoward(1);
        parsed = null;
        return start.Current == 'a';
    }
}
