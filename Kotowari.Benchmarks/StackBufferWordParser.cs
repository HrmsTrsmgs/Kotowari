using Marimo.Kotowari.Core;
using System.Diagnostics.CodeAnalysis;

namespace Marimo.Kotowari.Benchmarks;

/// <summary>短い語にはスタック領域、上限を超える語には配列を使う比較用パーサー。</summary>
/// <param name="word">順番に照合する語。</param>
/// <param name="ignoreCase">各文字の照合時に大文字と小文字を区別しない場合はtrue。</param>
/// <param name="whiteSpace">語の前後で繰り返し適用するパーサー。成功時に入力を進めること。</param>
internal sealed class StackBufferWordParser(string word, bool ignoreCase, Parser<char> whiteSpace)
    : WordParserAccumulationParser(word, ignoreCase, whiteSpace)
{
    /// <summary>スタックに置ける一時バッファの上限（char要素数）。</summary>
    internal const int StackBufferLimit = 256;

    /// <summary>語全体を照合し、語長に応じて確保先を選び、書き込んだ文字列を返す。</summary>
    /// <param name="start">前置空白を読む前の位置。</param>
    /// <param name="next">成功時は後置空白の直後、失敗時は開始位置。</param>
    /// <param name="parsed">成功時は実際に一致した入力文字をつないだ値。</param>
    /// <returns>すべての文字が一致した場合はtrue。</returns>
    protected override bool TryParseCore(Cursol start, out Cursol next, [MaybeNullWhen(false)] out string parsed)
    {
        var current = SkipWhiteSpace(start);
        Span<char> returnValue =
            Parsers.Length <= StackBufferLimit
                ? stackalloc char[Parsers.Length]
                : new char[Parsers.Length];
        var index = 0;
        foreach (var parser in Parsers)
        {
            if (!TryParseChild(parser, current, out var childNext, out var childParsed))
            {
                next = start;
                parsed = default;
                return false;
            }

            current = childNext;
            returnValue[index++] = childParsed;
        }

        current = SkipWhiteSpace(current);
        next = current;
        parsed = new string(returnValue);
        return true;
    }
}
