using Marimo.Kotowari;
using Marimo.Kotowari.Core;

namespace Marimo.Kotowari.Benchmarks.JsonParser;

/// <summary>実入力の終端を文字として読み続けないよう、文字列内の1文字を読む前に位置を検査する。</summary>
/// <param name="parser">終端に達していないときだけ使う文字規則。</param>
sealed class JsonStringCharacterParser(Parser<char> parser) : Parser<char>
{
    /// <summary>終端では開始位置で失敗し、それ以外では子の成否・文字・次の位置をそのまま返す。</summary>
    protected override bool TryParseCore(Cursol start, out Cursol next, out char parsed)
    {
        if (start.Index < start.Text.Length)
        {
            return TryParseChild(parser, start, out next, out parsed);
        }

        next = start;
        parsed = default;
        return false;
    }
}
