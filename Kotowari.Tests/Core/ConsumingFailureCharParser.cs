using Marimo.Kotowari.Core;

namespace Marimo.Kotowari.Tests.Core;

/// <summary>二文字先のカーソルで失敗し、呼び出し側がその位置を採用するかを調べるための子パーサー。</summary>
internal sealed class ConsumingFailureCharParser : Parser<char>
{
    /// <summary>開始位置から二文字進めたカーソルを出力して失敗する。</summary>
    /// <inheritdoc/>
    protected override bool TryParseCore(Cursol start, out Cursol next, out char parsed)
    {
        next = start.GoFoward(2);
        parsed = default;
        return false;
    }
}
