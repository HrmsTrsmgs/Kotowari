using Marimo.Kotowari.Core;

namespace Marimo.Kotowari.Benchmarks;

/// <summary>文字パーサーの構築と前後の空白処理だけを共有し、文字の収集は比較する方式ごとに実装する。</summary>
/// <param name="word">順番に照合する語。</param>
/// <param name="ignoreCase">各文字の照合時に大文字と小文字を区別しない場合はtrue。</param>
/// <param name="whiteSpace">語の前後で繰り返し適用するパーサー。成功時に入力を進めること。</param>
internal abstract class WordParserAccumulationParser(string word, bool ignoreCase, Parser<char> whiteSpace)
    : Parser<string>
{
    /// <summary>語の各文字に対応し、測定ごとに作り直さず、照合順に走査する子パーサー。</summary>
    protected Parser<char>[] Parsers { get; } = [.. word.Select(c => new CharParser(c, ignoreCase))];
    /// <summary>開始時と全字一致後に繰り返す空白規則。成功時に入力が進むことを前提とする。</summary>
    Parser<char> WhiteSpace { get; } = whiteSpace ?? throw new ArgumentNullException(nameof(whiteSpace));

    /// <summary>空白を連続して読み、最初の失敗より前に最後に成功した位置を返す。</summary>
    protected Cursol SkipWhiteSpace(Cursol current)
    {
        while (true)
        {
            if (!TryParseChild(WhiteSpace, current, out var next, out _)) return current;

            current = next;
        }
    }
}
